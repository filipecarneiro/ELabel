// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using ELabel.Data;
using ELabel.Extensions;
using ELabel.Turnstile;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace ELabel.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [EnableRateLimiting(IdentitySetup.LoginRateLimitPolicy)]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly TurnstileVerifier _turnstile;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<IdentityUser> signInManager, TurnstileVerifier turnstile, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _turnstile = turnstile;
            _logger = logger;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty(Name = TurnstileVerifier.TokenField)]
        public string TurnstileToken { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string ErrorMessage { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            public string Username { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl = UrlHelper.LocalOrDefault(Url, returnUrl, "~/Admin/");

            if (ModelState.IsValid)
            {
                // Before the password, so a bot that fails the check cannot lock the account.
                if (!await PassesTurnstileAsync())
                    return Page();

                var result = await _signInManager.PasswordSignInAsync(Input.Username, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    return LocalRedirect(returnUrl);
                }

                LogFailure(result.IsLockedOut ? "the account is locked out"
                    : result.RequiresTwoFactor ? "the account requires two-factor authentication, which is not supported"
                    : "wrong username or password");

                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Too many failed attempts. Try again later.");
                    return Page();
                }

                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return Page();
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }

        private async Task<bool> PassesTurnstileAsync()
        {
            switch (await _turnstile.VerifyAsync(TurnstileToken, HttpContext.RequestAborted))
            {
                case TurnstileOutcome.Passed:
                    return true;

                case TurnstileOutcome.Refused:
                    LogFailure("the Turnstile check was not passed");
                    ModelState.AddModelError(string.Empty, "Complete the verification below and try again.");
                    return false;

                default:
                    LogFailure("Turnstile is not available");
                    ModelState.AddModelError(string.Empty, "The verification service is not available. Try again later.");
                    return false;
            }
        }

        // Never the username: people type their password there by mistake, and an attacker chooses the text.
        private void LogFailure(string reason)
        {
            _logger.LogWarning("Login from {ClientAddress} failed: {Reason}", HttpContext.Connection.RemoteIpAddress, reason);
        }
    }
}
