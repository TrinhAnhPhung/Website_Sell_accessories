using System.Text.Json;
using System.Text.Json.Serialization;

namespace SportsStore.Services
{
    public interface IAddressService
    {
        Task<List<Province>> GetProvincesAsync();
        Task<List<District>> GetDistrictsAsync(int provinceId);
        Task<List<Ward>> GetWardsAsync(int districtId);
    }

    public class AddressService : IAddressService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AddressService> _logger;

        public AddressService(HttpClient httpClient, ILogger<AddressService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<List<Province>> GetProvincesAsync()
        {
            try
            {
                // Sử dụng API provinces.open-api.vn
                var response = await _httpClient.GetStringAsync("https://provinces.open-api.vn/api/p/");
                var provinces = JsonSerializer.Deserialize<List<Province>>(response, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return provinces ?? new List<Province>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching provinces");
                // Fallback data nếu API không hoạt động
                return GetFallbackProvinces();
            }
        }

        public async Task<List<District>> GetDistrictsAsync(int provinceId)
        {
            try
            {
                var response = await _httpClient.GetStringAsync($"https://provinces.open-api.vn/api/p/{provinceId}?depth=2");
                var provinceData = JsonSerializer.Deserialize<ProvinceDetail>(response, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return provinceData?.Districts ?? new List<District>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching districts for province {ProvinceId}", provinceId);
                return new List<District>();
            }
        }

        public async Task<List<Ward>> GetWardsAsync(int districtId)
        {
            try
            {
                var response = await _httpClient.GetStringAsync($"https://provinces.open-api.vn/api/d/{districtId}?depth=2");
                var districtData = JsonSerializer.Deserialize<DistrictDetail>(response, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                return districtData?.Wards ?? new List<Ward>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching wards for district {DistrictId}", districtId);
                return new List<Ward>();
            }
        }

        private List<Province> GetFallbackProvinces()
        {
            return new List<Province>
            {
                new Province { Code = 1, Name = "Hà Nội" },
                new Province { Code = 79, Name = "Hồ Chí Minh" },
                new Province { Code = 48, Name = "Đà Nẵng" },
                new Province { Code = 92, Name = "Cần Thơ" },
                new Province { Code = 31, Name = "Hải Phòng" }
            };
        }
    }

    // Models cho API tỉnh thành
    public class Province
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        // Property helper để convert sang string khi cần
        [JsonIgnore]
        public string CodeString => Code.ToString();
    }

    public class District
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("province_code")]
        public int Province_code { get; set; }
        
        // Property helper để convert sang string khi cần
        [JsonIgnore]
        public string CodeString => Code.ToString();
    }

    public class Ward
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("district_code")]
        public int District_code { get; set; }
        
        // Property helper để convert sang string khi cần
        [JsonIgnore]
        public string CodeString => Code.ToString();
    }

    public class ProvinceDetail
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("districts")]
        public List<District> Districts { get; set; } = new();
    }

    public class DistrictDetail
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("wards")]
        public List<Ward> Wards { get; set; } = new();
    }
}