using FoodyAppExamPrep2.DTOs;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;

namespace FoodyAppExamPrep2
{
    public class FoodPatchOperation
    {
        public int OperationType { get; set; }
        public string Path { get; set; }
        public string Op { get; set; }
        public string? From { get; set; }
        public string Value { get; set; }
    }
    public class Tests
    {

        private const string BaseUrl = "http://144.91.123.158:81";
        private const string Username = "test1112223";
        private const string Password = "test111";

        private static RestClient client = null;

        private static string? lastCreatedFoodId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
                var loginClient = new RestClient(BaseUrl);
                var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
                loginRequest.AddJsonBody(new
                {
                    userName = Username,
                    password = Password,
                });
                RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),$"Authentication failed. Status: {loginResponse.StatusCode}, Response: {loginResponse.Content}");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is not null or empty");

                using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
                string token = document.RootElement.GetProperty("accessToken").GetString();

                Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is not null or empty");


                client = new RestClient(new RestClientOptions(BaseUrl)
                {
                    Authenticator = new JwtAuthenticator(token)
                });
         }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateNewFood_WithRequiredFields_ShouldSucceed()
        {
            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(new FoodDTO
            {
                Name = "Test Food",
                Description = "Food created by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);
            Assert.That(response.Data, Is.Not.Null, response.Content);
            Assert.That(response.Data!.FoodId, Is.Not.Null.And.Not.Empty,
                $"Response did not contain foodId. Raw response: {response.Content}");

            lastCreatedFoodId = response.Data.FoodId;
        }

        [Test, Order(2)]

        public async Task EditFoodTitle_WithPatchRequest_ShouldSucceed()
        {
            var request = new RestRequest($"/api/Food/Edit/{lastCreatedFoodId}", Method.Patch);

            request.AddJsonBody(new[]
            {
            new FoodPatchOperation
        {
            OperationType = 0,
            Path = "/name",
            Op = "replace",
            From = null,
            Value = "Updated Test Food"
        }
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllFoods_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);
            JsonElement foods = document.RootElement;

            Assert.That(foods.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(foods.GetArrayLength(), Is.GreaterThan(0));

        }

        [Test, Order(4)]
        public async Task DeleteEditedFood_ShouldSucceed()
        {
            var request = new RestRequest($"/api/Food/Delete/{lastCreatedFoodId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
            $"URL: {client.BuildUri(request)}, ID: '{lastCreatedFoodId}', Body: {response.Content}");
        }

        [Test, Order(5)]
        public async Task CreateFood_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Create", Method.Post);
            request.AddJsonBody(new FoodDTO
            {
                Name = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingFood_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Edit/112233", Method.Patch);
            request.AddJsonBody(new[]
            {
                new { path = "/name", op = "replace", value = "Edited non-existing food" }});

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No food revues..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingFood_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Edit/112233", Method.Patch);
            request.AddJsonBody(new[]
            { new { path = "/name", op = "replace", value = "Edited non-existing food" }});

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No food revues..."));
        }
    }
}
