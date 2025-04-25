using DigitalDefender.Infrastructure.Models;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using DigitalDefender.Infrastructure.Core;

namespace Infrastructure.Context
{
    public partial class DigitalDefenderDBContext : MongoContext
    {
        public DigitalDefenderDBContext(MongoUrl url, IMongoClient client) : base(url, client)
        {
        }

        #region Properties

        public IMongoQueryable<Role> Roles
        {
            get
            {
                return this.Database.GetCollection<Role>((typeof(Role).Name.ToLowerInvariant())).AsQueryable(new AggregateOptions { AllowDiskUse = true });
            }
        }

        public IMongoCollection<Role> RoleCollection
        {
            get
            {
                return this.Database.GetCollection<Role>((typeof(Role).Name.ToLowerInvariant()));
            }
        }

        public IMongoQueryable<Post> Posts
        {
            get
            {
                return this.Database.GetCollection<Post>((typeof(Post).Name.ToLowerInvariant())).AsQueryable(new AggregateOptions { AllowDiskUse = true });
            }
        }

        public IMongoCollection<Post> PostCollection
        {
            get
            {
                return this.Database.GetCollection<Post>((typeof(Post).Name.ToLowerInvariant()));
            }
        }

        public IMongoQueryable<User> Users
        {
            get
            {
                return this.Database.GetCollection<User>((typeof(User).Name.ToLowerInvariant())).AsQueryable(new AggregateOptions { AllowDiskUse = true });
            }
        }

        public IMongoCollection<User> UserCollection
        {
            get
            {
                return this.Database.GetCollection<User>((typeof(User).Name.ToLowerInvariant()));
            }
        }

        public IMongoQueryable<Media> Medias
        {
            get
            {
                return this.Database.GetCollection<Media>((typeof(Media).Name.ToLowerInvariant())).AsQueryable(new AggregateOptions { AllowDiskUse = true });
            }
        }

        public IMongoCollection<Media> MediaCollection
        {
            get
            {
                return this.Database.GetCollection<Media>((typeof(Media).Name.ToLowerInvariant()));
            }
        }

        public IMongoQueryable<Activity> Activities
        {
            get
            {
                return this.Database.GetCollection<Activity>((typeof(Activity).Name.ToLowerInvariant())).AsQueryable(new AggregateOptions { AllowDiskUse = true });
            }
        }

        public IMongoCollection<Activity> ActivityCollection
        {
            get
            {
                return this.Database.GetCollection<Activity>((typeof(Media).Name.ToLowerInvariant()));
            }
        }

        #endregion
    }
}