using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using System.Text.Json;

namespace SportsStore.Services
{
    /// <summary>
    /// Service tích hợp Google Maps cho địa chỉ giao hàng
    /// </summary>
    public interface IGoogleMapsService
    {
        Task<List<DeliveryAddress>> GetUserAddressesAsync(int userId);
        Task<bool> SaveDeliveryAddressAsync(DeliveryAddress address);
        Task<bool> DeleteAddressAsync(int addressId);
        Task<bool> SetDefaultAddressAsync(int userId, int addressId);
        Task<AddressValidationResult> ValidateAddressAsync(string address);
        Task<List<string>> GetAddressSuggestionsAsync(string query, string location = "vietnam");
        Task<DistanceCalculationResult> CalculateDistanceAsync(string fromAddress, string toAddress);
        string GenerateGoogleMapsEmbedUrl(decimal latitude, decimal longitude);
        string GenerateDirectionsUrl(string fromAddress, string toAddress);
    }

    public class GoogleMapsService : IGoogleMapsService
    {
        private readonly DB_Entities _context;
        private readonly HttpClient _httpClient;
        private readonly string _googleMapsApiKey;
        private readonly ILogger<GoogleMapsService> _logger;

        public GoogleMapsService(
            DB_Entities context, 
            HttpClient httpClient, 
            IConfiguration configuration,
            ILogger<GoogleMapsService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _googleMapsApiKey = configuration["GoogleMaps:ApiKey"] ?? "";
            _logger = logger;
        }

        public async Task<List<DeliveryAddress>> GetUserAddressesAsync(int userId)
        {
            return await _context.DeliveryAddresses
                .Where(da => da.UserId == userId && da.IsActive)
                .OrderByDescending(da => da.IsDefault)
                .ThenByDescending(da => da.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> SaveDeliveryAddressAsync(DeliveryAddress address)
        {
            try
            {
                // Validate và enrich address với Google Maps API
                var validationResult = await ValidateAddressAsync(address.FullAddress);
                if (validationResult.IsValid)
                {
                    address.GoogleFormattedAddress = validationResult.FormattedAddress;
                    address.Latitude = validationResult.Latitude;
                    address.Longitude = validationResult.Longitude;
                    address.GooglePlaceId = validationResult.PlaceId;
                }

                // Nếu đây là địa chỉ mặc định, update các địa chỉ khác
                if (address.IsDefault)
                {
                    var existingAddresses = await _context.DeliveryAddresses
                        .Where(da => da.UserId == address.UserId && da.IsActive)
                        .ToListAsync();
                    
                    foreach (var existingAddress in existingAddresses)
                    {
                        existingAddress.IsDefault = false;
                    }
                }

                if (address.Id == 0)
                {
                    _context.DeliveryAddresses.Add(address);
                }
                else
                {
                    address.UpdatedDate = DateTime.Now;
                    _context.DeliveryAddresses.Update(address);
                }

                return await _context.SaveChangesAsync() > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving delivery address for user {UserId}", address.UserId);
                return false;
            }
        }

        public async Task<bool> DeleteAddressAsync(int addressId)
        {
            try
            {
                var address = await _context.DeliveryAddresses.FindAsync(addressId);
                if (address != null)
                {
                    address.IsActive = false;
                    return await _context.SaveChangesAsync() > 0;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> SetDefaultAddressAsync(int userId, int addressId)
        {
            try
            {
                var addresses = await _context.DeliveryAddresses
                    .Where(da => da.UserId == userId && da.IsActive)
                    .ToListAsync();

                foreach (var address in addresses)
                {
                    address.IsDefault = address.Id == addressId;
                }

                return await _context.SaveChangesAsync() > 0;
            }
            catch
            {
                return false;
            }
        }

        public async Task<AddressValidationResult> ValidateAddressAsync(string address)
        {
            try
            {
                if (string.IsNullOrEmpty(_googleMapsApiKey))
                {
                    // Fallback validation without API
                    return new AddressValidationResult
                    {
                        IsValid = !string.IsNullOrWhiteSpace(address),
                        FormattedAddress = address,
                        Message = "Địa chỉ được chấp nhận (không validate với Google Maps)"
                    };
                }

                var encodedAddress = Uri.EscapeDataString(address + ", Vietnam");
                var url = $"https://maps.googleapis.com/maps/api/geocode/json?address={encodedAddress}&key={_googleMapsApiKey}";

                var response = await _httpClient.GetStringAsync(url);
                var result = JsonSerializer.Deserialize<GoogleGeocodingResponse>(response, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                if (result?.Status == "OK" && result.Results?.Any() == true)
                {
                    var firstResult = result.Results[0];
                    return new AddressValidationResult
                    {
                        IsValid = true,
                        FormattedAddress = firstResult.FormattedAddress,
                        Latitude = (decimal)firstResult.Geometry.Location.Lat,
                        Longitude = (decimal)firstResult.Geometry.Location.Lng,
                        PlaceId = firstResult.PlaceId,
                        Message = "Địa chỉ hợp lệ"
                    };
                }

                return new AddressValidationResult
                {
                    IsValid = false,
                    Message = "Không tìm thấy địa chỉ. Vui lòng kiểm tra lại."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating address: {Address}", address);
                return new AddressValidationResult
                {
                    IsValid = false,
                    Message = "Không thể xác thực địa chỉ. Vui lòng thử lại."
                };
            }
        }

        public async Task<List<string>> GetAddressSuggestionsAsync(string query, string location = "vietnam")
        {
            try
            {
                if (string.IsNullOrEmpty(_googleMapsApiKey) || string.IsNullOrWhiteSpace(query))
                    return new List<string>();

                var encodedQuery = Uri.EscapeDataString(query);
                var url = $"https://maps.googleapis.com/maps/api/place/autocomplete/json?input={encodedQuery}&components=country:vn&key={_googleMapsApiKey}";

                var response = await _httpClient.GetStringAsync(url);
                var result = JsonSerializer.Deserialize<GooglePlacesAutocompleteResponse>(response, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                if (result?.Status == "OK" && result.Predictions?.Any() == true)
                {
                    return result.Predictions
                        .Select(p => p.Description)
                        .Take(5)
                        .ToList();
                }

                return new List<string>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting address suggestions for: {Query}", query);
                return new List<string>();
            }
        }

        public async Task<DistanceCalculationResult> CalculateDistanceAsync(string fromAddress, string toAddress)
        {
            try
            {
                if (string.IsNullOrEmpty(_googleMapsApiKey))
                {
                    return new DistanceCalculationResult
                    {
                        Success = false,
                        Message = "Google Maps API không khả dụng"
                    };
                }

                var encodedFrom = Uri.EscapeDataString(fromAddress);
                var encodedTo = Uri.EscapeDataString(toAddress);
                var url = $"https://maps.googleapis.com/maps/api/distancematrix/json?origins={encodedFrom}&destinations={encodedTo}&key={_googleMapsApiKey}";

                var response = await _httpClient.GetStringAsync(url);
                var result = JsonSerializer.Deserialize<GoogleDistanceMatrixResponse>(response, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                if (result?.Status == "OK" && result.Rows?.Any() == true)
                {
                    var element = result.Rows[0].Elements[0];
                    if (element.Status == "OK")
                    {
                        return new DistanceCalculationResult
                        {
                            Success = true,
                            DistanceText = element.Distance.Text,
                            DistanceValue = element.Distance.Value,
                            DurationText = element.Duration.Text,
                            DurationValue = element.Duration.Value
                        };
                    }
                }

                return new DistanceCalculationResult
                {
                    Success = false,
                    Message = "Không thể tính khoảng cách"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating distance from {From} to {To}", fromAddress, toAddress);
                return new DistanceCalculationResult
                {
                    Success = false,
                    Message = "Lỗi khi tính khoảng cách"
                };
            }
        }

        public string GenerateGoogleMapsEmbedUrl(decimal latitude, decimal longitude)
        {
            if (string.IsNullOrEmpty(_googleMapsApiKey))
                return $"https://www.google.com/maps/embed?pb=!1m14!1m12!1m3!1d3151.8354345093747!2d{longitude}!3d{latitude}!2m3!1f0!2f0!3f0!3m2!1i1024!2i768!4f13.1";

            return $"https://www.google.com/maps/embed/v1/place?key={_googleMapsApiKey}&q={latitude},{longitude}&zoom=15";
        }

        public string GenerateDirectionsUrl(string fromAddress, string toAddress)
        {
            var encodedFrom = Uri.EscapeDataString(fromAddress);
            var encodedTo = Uri.EscapeDataString(toAddress);
            return $"https://www.google.com/maps/dir/{encodedFrom}/{encodedTo}/";
        }
    }

    // DTOs for Google Maps API responses
    public class GoogleGeocodingResponse
    {
        public string Status { get; set; }
        public List<GoogleGeocodingResult> Results { get; set; }
    }

    public class GoogleGeocodingResult
    {
        public string FormattedAddress { get; set; }
        public GoogleGeometry Geometry { get; set; }
        public string PlaceId { get; set; }
    }

    public class GoogleGeometry
    {
        public GoogleLocation Location { get; set; }
    }

    public class GoogleLocation
    {
        public double Lat { get; set; }
        public double Lng { get; set; }
    }

    public class GooglePlacesAutocompleteResponse
    {
        public string Status { get; set; }
        public List<GooglePlacePrediction> Predictions { get; set; }
    }

    public class GooglePlacePrediction
    {
        public string Description { get; set; }
        public string PlaceId { get; set; }
    }

    public class GoogleDistanceMatrixResponse
    {
        public string Status { get; set; }
        public List<GoogleDistanceMatrixRow> Rows { get; set; }
    }

    public class GoogleDistanceMatrixRow
    {
        public List<GoogleDistanceMatrixElement> Elements { get; set; }
    }

    public class GoogleDistanceMatrixElement
    {
        public string Status { get; set; }
        public GoogleDistance Distance { get; set; }
        public GoogleDuration Duration { get; set; }
    }

    public class GoogleDistance
    {
        public string Text { get; set; }
        public int Value { get; set; }
    }

    public class GoogleDuration
    {
        public string Text { get; set; }
        public int Value { get; set; }
    }

    // Result DTOs
    public class AddressValidationResult
    {
        public bool IsValid { get; set; }
        public string FormattedAddress { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string PlaceId { get; set; }
        public string Message { get; set; }
    }

    public class DistanceCalculationResult
    {
        public bool Success { get; set; }
        public string DistanceText { get; set; }
        public int DistanceValue { get; set; }
        public string DurationText { get; set; }
        public int DurationValue { get; set; }
        public string Message { get; set; }
    }
}