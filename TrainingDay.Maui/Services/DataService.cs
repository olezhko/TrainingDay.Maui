using RestSharp;
using System.Text.Json;
using TrainingDay.Common.Communication;
using TrainingDay.Maui.Extensions;

namespace TrainingDay.Maui.Services
{
	public record ExerciseAiResponse(IEnumerable<ExerciseQueryResponse> Exercises);
	
    public interface IDataService
	{
		Task<IReadOnlyCollection<BlogResponse>> GetBlogsAsync(DateTime createdOffset);

        Task<BlogResponse> GetBlogAsync(int id);
		Task<ExerciseAiResponse> GetExercisesByQueryAsync(string query);
		Task<bool> PostActionAsync(string token, MobileActions action);
		Task<bool> SendFirebaseTokenAsync(string token, string culture, string zone);

        Task<IEnumerable<YoutubeVideoItem>> GetVideosAsync(string exerciseName);
	}

    public class DataService : IDisposable, IDataService
    {
		private static readonly TimeSpan BlogTimeout = TimeSpan.FromSeconds(10);

		private readonly RestClient _client;

		public DataService()
		{
            _client = new RestClient(new RestClientOptions($"{ConstantKeys.ApiBaseUrl}/api")
			{
				Timeout= TimeSpan.FromSeconds(2)
			});
        }

        public void Dispose()
		{
			_client?.Dispose();
		}

		private static RestRequest CreateRequest(string resource, Method method, object body = null)
		{
			var request = new RestRequest(resource, method);
			if (body != null)
			{
				request.AddJsonBody(body);
			}
			
			return request;
		}

		public async Task<IReadOnlyCollection<BlogResponse>> GetBlogsAsync(DateTime createdOffset)
		{
			var cultureId = Settings.CultureName.Contains("en", StringComparison.OrdinalIgnoreCase) ? 2 : 1;

			string createdQuery = createdOffset.ToString("yyyy-MM-dd HH:mm:ss");

			var request = CreateRequest($"/mobileblogs?cultureId={cultureId}&createdFilter={createdQuery}", Method.Get);
			var response = await _client.ExecuteAsync(request);
			return response.IsSuccessful
				? JsonSerializer.Deserialize<IReadOnlyCollection<BlogResponse>>(response.Content)
				: null;
		}

		public async Task<BlogResponse> GetBlogAsync(int id)
		{
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var request = CreateRequest($"/mobileblogs/{id}", Method.Get);
			request.Timeout = BlogTimeout;
			var response = await _client.ExecuteAsync(request);
			if (!response.IsSuccessful)
			{
				LoggingService.TrackError(new HttpRequestException(
					$"Loading blog {id} failed: {response.ResponseStatus}, HTTP {(int)response.StatusCode}",
					response.ErrorException));
				return null;
			}

			return JsonSerializer.Deserialize<BlogResponse>(response.Content, options);
		}

		public async Task<ExerciseAiResponse> GetExercisesByQueryAsync(string query)
		{
			var request = CreateRequest($"/exercises/query", Method.Post, new { Query = query });
			var response = await _client.ExecuteAsync(request);
			return response.IsSuccessful
				? JsonSerializer.Deserialize<ExerciseAiResponse>(response.Content)
				: new ExerciseAiResponse([]);
		}

        public async Task<bool> SendFirebaseTokenAsync(string token, string culture, string zone)
        {
            // Firebase may not have issued a token yet (first start); the server rejects an empty one
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            var model = new FirebaseTokenDto { Language = culture, Token = token, Zone = zone};
            var request = CreateRequest("/MobileTokens", Method.Post, model);
            var response = await _client.ExecuteAsync(request);
            return response.IsSuccessful;
        }

        public async Task<bool> PostActionAsync(string token, MobileActions action)
		{
			if (string.IsNullOrWhiteSpace(token))
			{
				return false;
			}

			var model = new MobileActionDto { Action = action, Token = token };
			var request = CreateRequest("/MobileTokens/action", Method.Post, model);
			var response = await _client.ExecuteAsync(request);
			return response.IsSuccessful;
		}

		public async Task<IEnumerable<YoutubeVideoItem>> GetVideosAsync(string exerciseName)
		{
			var request = CreateRequest($"/YouTubeVideos/{exerciseName}", Method.Get);
			var response = await _client.ExecuteAsync(request);
			return response.IsSuccessful
				? JsonSerializer.Deserialize<IEnumerable<YoutubeVideoItem>>(response.Content)
				: [];
		}
	}
}
