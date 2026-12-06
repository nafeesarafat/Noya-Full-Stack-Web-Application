using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using System.Globalization;

using System.Net.Http.Json;

namespace NewProject.UI.Services;

public class AuthApiClient
{
	private readonly HttpClient _http; 

	public AuthApiClient(HttpClient http)
	{
		_http = http; // HttpClient is the carrier of backend request
	}



    public async Task<(bool Success, string Message, string? Token, string? Name, string? Role, string? ProfileImage)>
        PostAsync(
            string endpoint,
            object data,
            string? token = null,
            CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(data)
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _http.SendAsync(request, ct);

        var result = await response.Content.ReadFromJsonAsync<ApiResult>(
            cancellationToken: ct);

        return (
            response.IsSuccessStatusCode,
            result?.Message ?? "Something went wrong.",
            result?.Token,
            result?.Name,
            result?.Role,
            result?.ProfileImage
        );
    }


    public async Task<(bool Success, string Message)> PostRegistrationAsync(
    string endpoint,
    string fullName,
    string email,
    string password,
    string gender,
    string? phoneNumber,
    DateTime? dateOfBirth,
    IFormFile? profileImage,
    CancellationToken ct = default)
{
    using var content = new MultipartFormDataContent();

    content.Add(
        new StringContent(fullName),
        "FullName");

    content.Add(
        new StringContent(email),
        "Email");

    content.Add(
        new StringContent(password),
        "Password");

    content.Add(
        new StringContent(gender),
        "Gender");

    if (!string.IsNullOrWhiteSpace(phoneNumber))
    {
        content.Add(
            new StringContent(phoneNumber),
            "PhoneNumber");
    }

    if (dateOfBirth.HasValue)
    {
        content.Add(
            new StringContent(
                dateOfBirth.Value.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture)),
            "DateOfBirth");
    }

    if (profileImage != null)
    {
        var stream = profileImage.OpenReadStream();

        var fileContent = new StreamContent(stream);

        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(
                profileImage.ContentType);

        content.Add(
            fileContent,
            "ProfileImage",
            profileImage.FileName);
    }

    using var response = await _http.PostAsync(
        endpoint,
        content,
        ct);

    var body = await response.Content.ReadFromJsonAsync<ApiResult>(
        cancellationToken: ct);

    return (
        response.IsSuccessStatusCode,
        body?.Message ?? "Request failed."
    );
}


	private sealed class ApiResult
	{
		public string? Message { get; set; }
		public string? Token { get; set; }

		public string? Name { get; set; }

		public string? Role { get; set; }

		public string? ProfileImage { get; set; }
        public bool Success { get; set; }
   
    }

	public async Task<(bool Success, string Message)> PostRegistrationAsync(
		string endpoint,
		string fullName,
		string email,
		string password,
		string gender,
		IFormFile? profileImage,
		CancellationToken ct = default)
	{
		using var content = new MultipartFormDataContent();
		content.Add(new StringContent(fullName), "FullName");
		content.Add(new StringContent(email), "Email");
		content.Add(new StringContent(password), "Password");
		content.Add(new StringContent(gender), "Gender");

		if (profileImage != null)
		{
			var stream = profileImage.OpenReadStream();
			var fileContent = new StreamContent(stream);
			fileContent.Headers.ContentType =
				new MediaTypeHeaderValue(profileImage.ContentType);
			content.Add(fileContent, "ProfileImage",
				profileImage.FileName);
		}

		using var response = await _http.PostAsync(endpoint, content, ct);
		var body = await response.Content.ReadFromJsonAsync<ApiResult>(
			cancellationToken: ct);

		return (response.IsSuccessStatusCode,
			body?.Message ?? "Request failed.");
	}
}