using ApiTest.Data;
using Perigon.AspNetCore.Models;
using Share.Models.Auth;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SystemMod.Models;

namespace ApiTest;

public class SystemUserTests
{
    [ClassDataSource<TestHttpClientData>(Shared = SharedType.PerTestSession)]
    [Test]
    public async Task LocalUserFlow_ShouldCreateRoleUserAndReturnCurrentUserInfo(TestHttpClientData httpClientData)
    {
        var adminClient = httpClientData.HttpClient;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var roleName = $"DeliveryLead{suffix}";
        var userName = $"flowuser{suffix}";
        var email = $"flowuser.{suffix}@example.com";
        const string password = "ProjectD.2026";

        var roleResponse = await adminClient.PostAsJsonAsync("/api/systemrole", new SystemRoleCreateDto
        {
            Name = roleName,
            DisplayName = $"Delivery Lead {suffix}",
            Description = "Integration test role",
        });

        await Assert.That(roleResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var createdRole = await roleResponse.Content.ReadFromJsonAsync<SystemRoleDto>();
        await Assert.That(createdRole).IsNotNull();

        var rolesResponse = await adminClient.GetAsync("/api/systemrole?pageIndex=1&pageSize=50");
        await Assert.That(rolesResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var roles = await rolesResponse.Content.ReadFromJsonAsync<PageList<SystemRoleDto>>();
        await Assert.That(roles).IsNotNull();

        var builtInUserRole = roles!.Data.FirstOrDefault(x => x.Name == Perigon.AspNetCore.Constants.WebConst.User);
        await Assert.That(builtInUserRole).IsNotNull();

        var userResponse = await adminClient.PostAsJsonAsync("/api/systemuser", new SystemUserCreateDto
        {
            UserName = userName,
            Email = email,
            RealName = $"Flow User {suffix}",
            Password = password,
            RoleIds = [builtInUserRole!.Id, createdRole!.Id],
        });

        await Assert.That(userResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var createdUser = await userResponse.Content.ReadFromJsonAsync<SystemUserDto>();
        await Assert.That(createdUser).IsNotNull();
        await Assert.That(createdUser!.Roles.Contains(Perigon.AspNetCore.Constants.WebConst.User)).IsTrue();
        await Assert.That(createdUser.Roles.Contains(roleName)).IsTrue();

        using var userClient = (GlobalHooks.App ?? throw new InvalidOperationException("App not started."))
            .CreateHttpClient("AdminService");

        var loginResponse = await userClient.PostAsJsonAsync("/api/systemuser/authorize", new SystemLoginDto
        {
            Email = email,
            Password = password,
        });

        await Assert.That(loginResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var token = await loginResponse.Content.ReadFromJsonAsync<AccessTokenDto>();
        await Assert.That(token).IsNotNull();
        await Assert.That(string.IsNullOrWhiteSpace(token!.AccessToken)).IsFalse();

        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        var userInfoResponse = await userClient.GetAsync("/api/systemuser/userinfo");

        await Assert.That(userInfoResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var userInfo = await userInfoResponse.Content.ReadFromJsonAsync<UserInfoDto>();
        await Assert.That(userInfo).IsNotNull();
        await Assert.That(userInfo!.Email).IsEqualTo(email);
        await Assert.That(userInfo.Username).IsEqualTo(userName);
        await Assert.That(userInfo.Roles.Contains(Perigon.AspNetCore.Constants.WebConst.User)).IsTrue();
        await Assert.That(userInfo.Roles.Contains(roleName)).IsTrue();
    }
}