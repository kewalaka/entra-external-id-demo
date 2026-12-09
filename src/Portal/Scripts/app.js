(function () {
  var signin = document.getElementById("signin");
  var shell = document.getElementById("shell");
  var googleButton = document.getElementById("google");
  var microsoftButton = document.getElementById("microsoft");
  var signinError = document.getElementById("signin-error");
  var profile = document.getElementById("profile");
  var who = document.getElementById("who");
  var csrfToken = null;

  function api(path, options) {
    var merged = { credentials: "same-origin" };
    if (options) {
      Object.keys(options).forEach(function (key) {
        merged[key] = options[key];
      });
    }
    return fetch(path, merged);
  }

  function signIn(provider) {
    var redirect = window.location.origin + "/";
    window.location.href = "/api/Account/Login?provider=" + encodeURIComponent(provider)
      + "&response_type=session&client_id=self&redirect_uri=" + encodeURIComponent(redirect);
  }

  function showSignIn(message) {
    csrfToken = null;
    shell.classList.add("hidden");
    signin.classList.remove("hidden");
    signinError.textContent = message || "";
    api("/api/Account/Providers")
      .then(function (response) { return response.json(); })
      .then(function (list) {
        var google = null;
        var microsoft = null;
        list.forEach(function (item) {
          if (item.Name === "Google") google = item;
          if (item.Name === "Microsoft") microsoft = item;
        });
        googleButton.dataset.enabled = google && google.Enabled ? "true" : "false";
        microsoftButton.dataset.enabled = microsoft && microsoft.Enabled ? "true" : "false";
      })
      .catch(function () {
        googleButton.dataset.enabled = "false";
        microsoftButton.dataset.enabled = "false";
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

  function renderProfile(user) {
    signin.classList.add("hidden");
    shell.classList.remove("hidden");
    who.textContent = user.Name || user.Email || user.UserId;
    csrfToken = user.csrf || null;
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

  function showHome() {
    api("/api/Account/UserInfo").then(function (response) {
      if (!response.ok) {
        showSignIn("Sign in again.");
        return;
      }
      return response.json().then(renderProfile);
    });
  }

  document.getElementById("signout").addEventListener("click", function () {
    var headers = { "Content-Type": "application/json" };
    if (csrfToken) headers["X-Portal-Csrf"] = csrfToken;
    api("/api/Account/Logout", { method: "POST", headers: headers }).finally(function () {
      csrfToken = null;
      location.hash = "#/signin";
      showSignIn();
    });
  });

  window.addEventListener("hashchange", route);
  route();

  function route() {
    if ((location.hash || "#/signin") === "#/signin") showSignIn();
    else showHome();
  }
}());