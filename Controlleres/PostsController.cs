using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;
using System.Net.Http;
using System.Text.Json;

namespace RedisCacheExample.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostsController : ControllerBase
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly HttpClient _httpClient;

        public PostsController(IConnectionMultiplexer redis)
        {
            _redis = redis;
            _httpClient = new HttpClient();
        }

        [HttpGet]
        public async Task<IActionResult> GetPosts()
        {
            var db = _redis.GetDatabase();
            string cacheKey = "posts";

            // 1️⃣ چک کردن Redis
            var cachedPosts = await db.StringGetAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedPosts))
            {
                return Ok(JsonSerializer.Deserialize<object>(cachedPosts));
            }

            // 2️⃣ اگر کش نبود، از API اصلی بگیر
            var response = await _httpClient.GetAsync("https://jsonplaceholder.typicode.com/posts");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();

            // 3️⃣ ذخیره در Redis با TTL 60 ثانیه
            await db.StringSetAsync(cacheKey, content, TimeSpan.FromSeconds(60));

            return Ok(JsonSerializer.Deserialize<object>(content));
        }
    }
}
