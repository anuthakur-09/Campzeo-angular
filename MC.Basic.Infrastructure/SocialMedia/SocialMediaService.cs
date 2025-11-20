using MC.Basic.Domains.Entities;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MC.Basic.Persistance;
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Application.Models.Post;
using MC.Basic.Application.Contracts.Infrasructure;

namespace MC.Basic.Infrastructure.SocialMedia
{
    public class SocialMediaService : ISocialMediaService
    {
        private readonly BasicDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IPlatformConfigurationRepository _platformConfigurationRepository;
        private readonly IUserRepository _userRepository;
        public SocialMediaService(BasicDbContext context, HttpClient httpClient,IPlatformConfigurationRepository platformConfigurationRepository ,IUserRepository userRepository)
        {
            _context = context;
            _httpClient = httpClient;
            _platformConfigurationRepository = platformConfigurationRepository;
            _userRepository = userRepository;
        }
        public async Task<string> PostToFacbook(PostData post)
        {
            var attachments = new List<string>();

            // Directly use image URLs (no base64 conversion)
            foreach(var imageUrl in post.Images)
            {
                // Download the image from the URL
                using var imageResponse = await _httpClient.GetAsync(imageUrl);
                if(!imageResponse.IsSuccessStatusCode)
                {
                    throw new Exception($"Failed to download image from URL: {imageUrl}");
                }
                var imageBytes = await imageResponse.Content.ReadAsByteArrayAsync();
                var byteContent = new ByteArrayContent(imageBytes);
                byteContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");

                var uploadImageUrl = $"https://graph.facebook.com/v19.0/{post.PageId}/photos";

                var content = new MultipartFormDataContent
                {
                    { new StringContent(post.PageAccessToken), "access_token" },
                    { new StringContent("false"), "published" },
                    { byteContent, "source", "image.jpg" }
                };

                var uploadResponse = await _httpClient.PostAsync(uploadImageUrl, content);
                var uploadContent = await uploadResponse.Content.ReadAsStringAsync();

                if(!uploadResponse.IsSuccessStatusCode)
                {
                    throw new Exception($"Image upload failed: {uploadContent}");
                }

                var mediaId = JObject.Parse(uploadContent)["id"]?.ToString();
                if(mediaId != null)
                {
                    attachments.Add($"{{\"media_fbid\":\"{mediaId}\"}}");
                }
            }

            // Directly use video URLs (no base64 conversion)
            foreach(var videoUrl in post.Videos)
            {
                // Download the video from the URL
                using var videoResponse = await _httpClient.GetAsync(videoUrl);
                if(!videoResponse.IsSuccessStatusCode)
                {
                    throw new Exception($"Failed to download video from URL: {videoUrl}");
                }
                var videoBytes = await videoResponse.Content.ReadAsByteArrayAsync();
                var byteContent = new ByteArrayContent(videoBytes);
                byteContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/mp4");

                var uploadVideoUrl = $"https://graph.facebook.com/v19.0/{post.PageId}/videos";
                var content = new MultipartFormDataContent
                {
                    { new StringContent(post.PageAccessToken), "access_token" },
                    { new StringContent("false"), "published" },
                    { byteContent, "source", "video.mp4" }
                };

                var uploadResponse = await _httpClient.PostAsync(uploadVideoUrl, content);
                var uploadContent = await uploadResponse.Content.ReadAsStringAsync();

                if(!uploadResponse.IsSuccessStatusCode)
                {
                    throw new Exception($"Video upload failed: {uploadContent}");
                }

                var mediaId = JObject.Parse(uploadContent)["id"]?.ToString();
                if(mediaId != null)
                {
                    attachments.Add($"{{\"media_fbid\":\"{mediaId}\"}}");
                }
            }

            var postUrl = $"https://graph.facebook.com/v19.0/{post.PageId}/feed";
            var postData = new Dictionary<string, string>
            {
                { "access_token", post.PageAccessToken },
                { "message", post.Message }
            };

            if(attachments.Any())
            {
                postData["attached_media"] = "[" + string.Join(",", attachments) + "]";
            }

            var json = JsonConvert.SerializeObject(postData);
            var stringContent = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(postUrl, stringContent);

            var result = await response.Content.ReadAsStringAsync();

            if(!response.IsSuccessStatusCode)
            {
                throw new Exception($"Post failed: {result}");
            }
            var postResult = JObject.Parse(result);
            var createdPostId = postResult["id"]?.ToString();

            var mediaUrls = new List<string>();
            mediaUrls.AddRange(post.Images);
            mediaUrls.AddRange(post.Videos);

            var newPost = new PostTransaction
            {
                Platform = "Facebook",
                PostId = createdPostId,
                AccountId = post.PageId,
                Message = post.Message,
                MediaUrls = JsonConvert.SerializeObject(mediaUrls),
                PostType = mediaUrls.Any(v => v.EndsWith(".mp4")) ? "video" :
                           mediaUrls.Any() ? "image" : "text",
                CreatedAt = DateTime.UtcNow,
                AccessToken = post.PageAccessToken,
                IsScheduled = false,
                Published = true,
                PublishedAt = DateTime.UtcNow
            };

            _context.PostTransactions.Add(newPost);
            await _context.SaveChangesAsync();
            return result;
        }
        
    }
}
