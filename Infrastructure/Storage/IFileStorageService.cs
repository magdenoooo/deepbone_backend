namespace deepbone_backend.Infrastructure.Storage;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(IFormFile file, string folderPath);
    Task<bool> DeleteFileAsync(string filePath);
    Task<byte[]> GetFileAsync(string filePath);
    string GetFileUrl(string filePath);
    Task<List<string>> GetFilesAsync(string folderPath);
}