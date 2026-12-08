(function () {
  var storageKey = "portal.auth";
  var signin = document.getElementById("signin");
  var shell = document.getElementById("shell");
  var googleButton = document.getElementById("google");
  var microsoftButton = document.getElementById("microsoft");
  var emailButton = document.getElementById("email");
  var signinError = document.getElementById("signin-error");
  var profile = document.getElementById("profile");
  var who = document.getElementById("who");

  function auth() {
    try {
      return JSON.parse(sessionStorage.getItem(storageKey) || "null");
    } catch (e) {
      return null;
    }
  }

  function saveAuth(value) {
    if (value) sessionStorage.setItem(storageKey, JSON.stringify(value));
    else sessionStorage.removeItem(storageKey);
  }

  function captureFragment() {
    var raw = window.location.hash.replace(/^#/, "");
    if (raw.indexOf("access_token=") === -1) return;
    var query = raw.indexOf("?") >= 0 ? raw.slice(raw.indexOf("?") + 1) : raw;
    var params = new URLSearchParams(query);
    var token = params.get("access_token");
    if (!token) return;
    saveAuth({ token: token, refresh_token: params.get("refresh_token") });
    history.replaceState(null, "", "/#/home");
  }

  function signIn(provider) {
    var redirect = window.location.origin + "/";
    window.location.href = "/api/Account/Login?provider=" + encodeURIComponent(provider)
      + "&response_type=token&client_id=self&redirect_uri=" + encodeURIComponent(redirect);
  }

  function showSignIn(message) {
    shell.classList.add("hidden");
    signin.classList.remove("hidden");
    signinError.textContent = message || "";
    fetch("/api/Account/Providers")
      .then(function (response) { return response.json(); })
      .then(function (list) {
        var google = null;
        var microsoft = null;
        var email = null;
        list.forEach(function (item) {
          if (item.Name === "Google") google = item;
          if (item.Name === "Microsoft") microsoft = item;
          if (item.Name === "ExternalId") email = item;
        });
        googleButton.dataset.enabled = google && google.Enabled ? "true" : "false";
        microsoftButton.dataset.enabled = microsoft && microsoft.Enabled ? "true" : "false";
        emailButton.dataset.enabled = email && email.Enabled ? "true" : "false";
      })
      .catch(function () {
        googleButton.dataset.enabled = "false";
        microsoftButton.dataset.enabled = "false";
        emailButton.dataset.enabled = "false";
        signinError.textContent = "The sign-in service did not respond.";
      });
  }

  googleButton.addEventListener("click", function () {
    if (googleButton.dataset.enabled !== "true") {
      signinError.textContent = "Google sign-in needs a client id and secret on this site.";
      return;
    }
    signIn("Google");
  });

  microsoftButton.addEventListener("click", function () {
    if (microsoftButton.dataset.enabled !== "true") {
      signinError.textContent = "Microsoft sign-in needs a client id and secret on this site.";
      return;
    }
    signIn("Microsoft");
  });

  emailButton.addEventListener("click", function () {
    if (emailButton.dataset.enabled !== "true") {
      signinError.textContent = "Email sign-in needs a client id, secret, and authority on this site.";
      return;
    }
    signIn("ExternalId");
  });

  function renderProfile(user) {
    signin.classList.add("hidden");
    shell.classList.remove("hidden");
    who.textContent = user.Name || user.Email || user.UserId;
    profile.innerHTML = "";
    ["Name", "Email", "Provider", "Subject", "UserId"].forEach(function (key) {
      var dt = document.createElement("dt");
      var dd = document.createElement("dd");
      dt.textContent = key;
      dd.textContent = user[key] || "";
      profile.appendChild(dt);
      profile.appendChild(dd);
    });
  }

  function refresh() {
    var current = auth();
    if (!current || !current.refresh_token) return Promise.resolve(false);
    return fetch("/api/Account/Refresh", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refresh_token: current.refresh_token })
    }).then(function (response) {
      if (!response.ok) {
        saveAuth(null);
        return false;
      }
      return response.json().then(function (body) {
        saveAuth({ token: body.access_token, refresh_token: body.refresh_token });
        return true;
      });
    });
  }

  function api(path, attempt) {
    var current = auth();
    return fetch(path, {
      headers: { Authorization: "Bearer " + (current ? current.token : "") }
    }).then(function (response) {
      if (response.status === 401 && attempt !== 1) {
        return refresh().then(function (ok) {
          return ok ? api(path, 1) : response;
        });
      }
      return response;
    });
  }

  function showHome() {
    if (!auth()) {
      showSignIn();
      return;
    }
    api("/api/Account/UserInfo").then(function (response) {
      if (!response.ok) {
        saveAuth(null);
        showSignIn("Sign in again.");
        return;
      }
      return response.json().then(renderProfile);
    });
  }

  document.getElementById("signout").addEventListener("click", function () {
    var current = auth();
    fetch("/api/Account/Logout", {
      method: "POST",
      headers: { Authorization: "Bearer " + (current ? current.token : "") }
    }).finally(function () {
      saveAuth(null);
      location.hash = "#/signin";
      showSignIn();
    });
  });

  function signInErrorFromLocation() {
    var raw = (location.hash || "").replace(/^#/, "");
    var query = raw.indexOf("?") >= 0 ? raw.slice(raw.indexOf("?") + 1) : "";
    var params = new URLSearchParams(query);
    if (params.get("error") === "missing-oid") return "Email sign-in did not return an object id.";
    if (params.get("error") === "missing-subject") return "Microsoft sign-in did not return a subject.";
    return "";
  }

  window.addEventListener("hashchange", route);
  captureFragment();
  route();

  function route() {
    if ((location.hash || "#/signin").indexOf("#/signin") === 0) showSignIn(signInErrorFromLocation());
    else showHome();
  }
}());
