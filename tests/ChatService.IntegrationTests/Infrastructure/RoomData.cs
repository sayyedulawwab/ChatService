using System.Net.Http.Json;
using ChatService.API.Controllers;
using ChatService.API.Controllers.Rooms;
using ChatService.Application.Rooms;

namespace ChatService.IntegrationTests.Infrastructure;

internal static class RoomData
{
    /// <summary>Creates a room through the API; the owner becomes its admin.</summary>
    public static async Task<Guid> CreateAsync(TestUser owner, string name = "General", string? password = null)
    {
        HttpResponseMessage response = await owner.Client.PostAsJsonAsync("/api/v1/rooms", new CreateRoomRequest(name, password));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    public static async Task<RoomDetailsResponse> GetAsync(TestUser user, Guid roomId) =>
        (await user.Client.GetFromJsonAsync<RoomDetailsResponse>($"/api/v1/rooms/{roomId}"))!;
}
