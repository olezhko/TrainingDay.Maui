using RestSharp;
using System.Text.Json;
using TrainingDay.Common.Models;
using TrainingDay.Maui.Extensions;

namespace TrainingDay.Maui.Services;

public interface ISocialWorkoutsService
{
    Task ShareWorkoutAsync(ShareSocialWorkoutRequest workout);

    Task<IReadOnlyList<SocialWorkoutDto>> GetFeedAsync(int page, int pageSize);

    Task<bool> LikeAsync(string serverId);

    Task<bool> UnlikeAsync(string serverId);

    /// <summary>Records one 'Add to my workouts' click. Returns the new count, or null if the call failed.</summary>
    Task<int?> RegisterAddedToWorkoutsAsync(string serverId);
}

public class HttpSocialWorkoutsService : IDisposable, ISocialWorkoutsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IAuthService authService;
    private readonly RestClient client;

    public HttpSocialWorkoutsService(IAuthService authService)
    {
        this.authService = authService;
        client = new RestClient(new RestClientOptions($"{ConstantKeys.ApiBaseUrl}/api/v1/SocialWorkouts")
        {
            Timeout = TimeSpan.FromSeconds(10)
        });
    }

    public void Dispose()
    {
        client?.Dispose();
    }

    public async Task ShareWorkoutAsync(ShareSocialWorkoutRequest workout)
    {
        // Logged-out users (or an expired session that can't be refreshed) share as the server's Anonymous user.
        var request = await authService.EnsureValidTokenAsync()
            ? CreateAuthorizedRequest(string.Empty, Method.Post)
            : new RestRequest(string.Empty, Method.Post);
        request.AddJsonBody(workout);
        await client.ExecuteAsync(request);
    }

    public async Task<IReadOnlyList<SocialWorkoutDto>> GetFeedAsync(int page, int pageSize)
    {
        var request = CreateAuthorizedRequest(string.Empty, Method.Get);
        request.AddQueryParameter("page", page);
        request.AddQueryParameter("pageSize", pageSize);

        var response = await client.ExecuteAsync(request);
        if (!response.IsSuccessful)
        {
            return [];
        }

        var result = JsonSerializer.Deserialize<PagedResult<SocialWorkoutDto>>(response.Content, JsonOptions);
        return result?.Items ?? [];
    }

    public async Task<bool> LikeAsync(string serverId)
    {
        if (!await authService.EnsureValidTokenAsync())
        {
            return false;
        }

        var request = CreateAuthorizedRequest($"{serverId}/like", Method.Post);
        var response = await client.ExecuteAsync(request);
        return response.IsSuccessful;
    }

    public async Task<bool> UnlikeAsync(string serverId)
    {
        if (!await authService.EnsureValidTokenAsync())
        {
            return false;
        }

        var request = CreateAuthorizedRequest($"{serverId}/like", Method.Delete);
        var response = await client.ExecuteAsync(request);
        return response.IsSuccessful;
    }

    public async Task<int?> RegisterAddedToWorkoutsAsync(string serverId)
    {
        // Anonymous endpoint: counting works for logged-out users too.
        var request = new RestRequest($"{serverId}/added-to-workouts", Method.Post);
        var response = await client.ExecuteAsync(request);
        if (!response.IsSuccessful || !int.TryParse(response.Content, out var count))
        {
            return null;
        }

        return count;
    }

    private RestRequest CreateAuthorizedRequest(string resource, Method method)
    {
        var request = new RestRequest(resource, method);
        request.AddHeader("Authorization", $"Bearer {Settings.AuthToken}");
        return request;
    }
}
