using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public interface IStorageService
    {
        string StorageDirectory { get; }
        string StorageName { get; }
        
        // S3 operations
        Task<string> UploadFileAsync(byte[] fileData, string s3Key);
        Task<byte[]> DownloadFileAsync(string s3Key);
        Task DeleteFileAsync(string s3Key);
        Task<bool> FileExistsAsync(string s3Key);
        Task<long> GetFileSizeAsync(string s3Key);
        Task<bool> ValidateCredentialsAsync();
    }
}
