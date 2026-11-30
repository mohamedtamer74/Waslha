using Microsoft.AspNetCore.Http;


namespace Templete.Domain.Interfaces
{
    public interface IImageServices
    {
        Task<(bool IsUploaded, string? result)> loadImage(IFormFile file, string folder);
        void Delete(string imagePath);
    }
}
