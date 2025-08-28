using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    public class S3StorageService : IStorageService
    {
        private readonly IAmazonS3 _s3Client;
        private readonly IConfiguration _configuration;
        private readonly string _bucketName;

        public S3StorageService(IAmazonS3 s3Client, IConfiguration configuration)
        {
            _s3Client = s3Client;
            _configuration = configuration;
            _bucketName = _configuration["S3:BucketName"] ?? throw new InvalidOperationException("FIXED: S3:BucketName is not configured - this should be the new error message");
        }

        public string StorageDirectory => _bucketName;

        public string StorageName => "S3 Storage";

        public async Task<bool> ValidateCredentialsAsync()
        {
            try
            {
                Console.WriteLine("[AWS VALIDATION] Testing S3 credentials...");
                Console.WriteLine($"[AWS VALIDATION] Bucket: {_bucketName}");
                Console.WriteLine($"[AWS VALIDATION] Region: {_s3Client.Config.RegionEndpoint}");
                
                // Try to list objects in the bucket (this requires valid credentials)
                var request = new ListObjectsV2Request
                {
                    BucketName = _bucketName,
                    MaxKeys = 1
                };
                
                var response = await _s3Client.ListObjectsV2Async(request);
                Console.WriteLine($"[AWS VALIDATION] ✅ SUCCESS - Credentials valid, bucket accessible");
                Console.WriteLine($"[AWS VALIDATION] Found {response.KeyCount} objects in bucket");
                return true;
            }
            catch (AmazonS3Exception ex)
            {
                Console.WriteLine($"[AWS VALIDATION] ❌ S3 ERROR - {ex.ErrorCode}: {ex.Message}");
                if (ex.ErrorCode == "InvalidAccessKeyId")
                {
                    Console.WriteLine("[AWS VALIDATION] → Invalid AWS Access Key ID");
                }
                else if (ex.ErrorCode == "SignatureDoesNotMatch")
                {
                    Console.WriteLine("[AWS VALIDATION] → Invalid AWS Secret Access Key");
                }
                else if (ex.ErrorCode == "NoSuchBucket")
                {
                    Console.WriteLine("[AWS VALIDATION] → Bucket does not exist or no access");
                }
                else if (ex.ErrorCode == "AccessDenied")
                {
                    Console.WriteLine("[AWS VALIDATION] → Access denied to bucket");
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AWS VALIDATION] ❌ GENERAL ERROR - {ex.Message}");
                Console.WriteLine($"[AWS VALIDATION] Exception type: {ex.GetType().Name}");
                return false;
            }
        }

        public async Task<string> UploadFileAsync(byte[] fileData, string s3Key)
    {
        try
        {
            Console.WriteLine($"[S3 DEBUG] Starting upload - Bucket: {_bucketName}, Key: {s3Key}, Size: {fileData.Length} bytes");
            
            var request = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = s3Key,
                InputStream = new MemoryStream(fileData),
                ContentType = GetContentType(s3Key),
                ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
            };

            Console.WriteLine($"[S3 DEBUG] Calling PutObjectAsync - ContentType: {request.ContentType}");
            var response = await _s3Client.PutObjectAsync(request);
            
            Console.WriteLine($"[S3 DEBUG] PutObjectAsync response - Status: {response.HttpStatusCode}");
            
            if (response.HttpStatusCode == System.Net.HttpStatusCode.OK)
            {
                Console.WriteLine($"[S3 SUCCESS] Upload completed successfully - Key: {s3Key}");
                return s3Key;
            }
            
            var errorMsg = $"Failed to upload file to S3. Status: {response.HttpStatusCode}";
            Console.WriteLine($"[S3 ERROR] {errorMsg}");
            throw new Exception(errorMsg);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[S3 ERROR] Upload failed - Key: {s3Key}, Error: {ex.Message}");
            Console.WriteLine($"[S3 ERROR] Exception type: {ex.GetType().Name}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[S3 ERROR] Inner exception: {ex.InnerException.Message}");
            }
            throw new Exception($"Error uploading file to S3: {ex.Message}", ex);
        }
    }

        public async Task<byte[]> DownloadFileAsync(string s3Key)
        {
            try
            {
                var request = new GetObjectRequest
                {
                    BucketName = _bucketName,
                    Key = s3Key
                };

                using var response = await _s3Client.GetObjectAsync(request);
                using var memoryStream = new MemoryStream();
                await response.ResponseStream.CopyToAsync(memoryStream);
                return memoryStream.ToArray();
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                throw new FileNotFoundException($"File not found in S3: {s3Key}");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error downloading file from S3: {ex.Message}", ex);
            }
        }

        public async Task DeleteFileAsync(string s3Key)
        {
            try
            {
                var request = new DeleteObjectRequest
                {
                    BucketName = _bucketName,
                    Key = s3Key
                };

                var response = await _s3Client.DeleteObjectAsync(request);
                
                if (response.HttpStatusCode != System.Net.HttpStatusCode.NoContent)
                {
                    throw new Exception($"Failed to delete file from S3. Status: {response.HttpStatusCode}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error deleting file from S3: {ex.Message}", ex);
            }
        }

        public async Task<bool> FileExistsAsync(string s3Key)
        {
            try
            {
                var request = new GetObjectMetadataRequest
                {
                    BucketName = _bucketName,
                    Key = s3Key
                };

                await _s3Client.GetObjectMetadataAsync(request);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public async Task<long> GetFileSizeAsync(string s3Key)
        {
            try
            {
                var request = new GetObjectMetadataRequest
                {
                    BucketName = _bucketName,
                    Key = s3Key
                };

                var response = await _s3Client.GetObjectMetadataAsync(request);
                return response.ContentLength;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                throw new FileNotFoundException($"File not found in S3: {s3Key}");
            }
        }

        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".mp4" => "video/mp4",
                ".avi" => "video/avi",
                ".mov" => "video/quicktime",
                ".wmv" => "video/x-ms-wmv",
                ".pdf" => "application/pdf",
                ".txt" => "text/plain",
                ".json" => "application/json",
                _ => "application/octet-stream"
            };
        }
    }
}
