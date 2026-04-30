using SystemMod.Managers;
using SystemMod.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;

namespace SystemMod.Controllers;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/systemuser")]
public class SystemUserController(
    Localizer localizer,
    SystemUserManager manager,
    IUserContext user,
    ILogger<SystemUserController> logger
) : RestControllerBase<SystemUserManager>(localizer, manager, user, logger)
{
    private const string MicrosoftScheme = "Microsoft";
    private const string GoogleScheme = "Google";

    [AllowAnonymous]
    [HttpGet("sso/{provider}")]
    public IActionResult StartSsoLogin(string provider, [FromQuery] string returnUrl = "/login")
    {
        var scheme = GetProviderScheme(provider);
        var safeReturnUrl = NormalizeReturnUrl(returnUrl);
        var props = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(HandleSsoCallback), new { provider, returnUrl = safeReturnUrl }),
        };
        return Challenge(props, scheme);
    }

    [AllowAnonymous]
    [HttpPost("authorize")]
    public async Task<ActionResult<AccessTokenDto>> Authorize(
        SystemLoginDto dto,
        CancellationToken cancellationToken
    )
    {
        var token = await _manager.AuthorizeAsync(dto, cancellationToken);
        return token is null ? Unauthorized() : token;
    }

    [AllowAnonymous]
    [HttpGet("sso/{provider}/callback")]
    public async Task<IActionResult> HandleSsoCallback(
        string provider,
        [FromQuery] string returnUrl = "/login",
        CancellationToken cancellationToken = default
    )
    {
        _ = GetProviderScheme(provider);

        var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            return Unauthorized();
        }

        var principal = authResult.Principal;
        var email = principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest("SSO identity does not include email.");
        }

        var userName = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
            ?? email.Split('@')[0];
        var realName = principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        var avatarUrl = principal.FindFirst("picture")?.Value;

        var result = await _manager.AuthorizeExternalAsync(email, userName, realName, avatarUrl, cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        var target = AppendTokensToReturnUrl(NormalizeReturnUrl(returnUrl), result.Token, provider);
        return Redirect(target);
    }

    [Authorize(Policy = WebConst.User)]
    [HttpGet("userinfo")]
    public async Task<ActionResult<UserInfoDto>> GetCurrentUserInfo(CancellationToken cancellationToken)
    {
        var info = await _manager.GetCurrentUserInfoAsync(cancellationToken);
        return info is null ? Unauthorized() : info;
    }

    [Authorize(Policy = WebConst.AdminUser)]
    [HttpGet]
    public async Task<ActionResult<PageList<SystemUserDto>>> List(
        [FromQuery] SystemUserFilter filter,
        CancellationToken cancellationToken
    )
    {
        return await _manager.ListAsync(filter, cancellationToken);
    }

    [Authorize(Policy = WebConst.AdminUser)]
    [HttpPost]
    public async Task<ActionResult<SystemUserDto>> Create(
        SystemUserCreateDto dto,
        CancellationToken cancellationToken
    )
    {
        var user = await _manager.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = user.Id }, user);
    }

    [Authorize(Policy = WebConst.AdminUser)]
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        SystemUserUpdateDto dto,
        CancellationToken cancellationToken
    )
    {
        await _manager.UpdateAsync(id, dto, cancellationToken);
        return NoContent();
    }

    private static string GetProviderScheme(string provider)
    {
        return provider.Trim().ToLowerInvariant() switch
        {
            "microsoft" => MicrosoftScheme,
            "google" => GoogleScheme,
            _ => throw new BusinessException("Unsupported SSO provider.", StatusCodes.Status400BadRequest),
        };
    }

    private static string AppendTokensToReturnUrl(string returnUrl, AccessTokenDto token, string provider)
    {
        var baseUrl = string.IsNullOrWhiteSpace(returnUrl) ? "/login" : returnUrl;
        var fragment = QueryHelpers.AddQueryString(string.Empty, new Dictionary<string, string?>
        {
            ["accessToken"] = token.AccessToken,
            ["refreshToken"] = token.RefreshToken,
            ["expiresIn"] = token.ExpiresIn.ToString(),
            ["provider"] = provider,
        });

        return $"{baseUrl}#{fragment.TrimStart('?')}";
    }

    private static string NormalizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/login";
        }

        var candidate = returnUrl.Trim();
        if (!candidate.StartsWith('/') || candidate.StartsWith("//") || candidate.Contains('\\'))
        {
            return "/login";
        }

        return candidate;
    }
}
