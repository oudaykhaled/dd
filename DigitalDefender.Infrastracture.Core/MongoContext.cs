using System;
using System.Linq;
using MongoDB.Driver;
using MongoDB.Driver.Linq;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Class MongoContext.
    /// </summary>
    /// <seealso cref="DigitalDefender.Infrastructure.Core.IMongoContext" />
    public class MongoContext : IMongoContext, IDisposable
    {
        private bool disposed = false;
        private IMongoDatabase _database;
        private IMongoClient _client;
        private MongoUrl _url;

        /// <summary>
        /// Initializes a new instance of the <see cref="MongoContext" /> class.
        /// </summary>
        /// <param name="connectionString">The connection string.</param>
        public MongoContext(MongoUrl url, IMongoClient client)
        {
            _client = client;
            _url = url;
            if (_client != null)
                _database = _client.GetDatabase(_url.DatabaseName);
        }

        /// <summary>
        /// Gets the database.
        /// </summary>
        /// <value>The database.</value>
        public IMongoDatabase Database
        {
            get
            {
                return this._database;
            }
        }

        /// <summary>
        /// Gets the client.
        /// </summary>
        /// <value>The client.</value>
        public IMongoClient Client
        {
            get
            {
                return this._client;
            }
        }

        /// <summary>
        /// Gets the mongo URL.
        /// </summary>
        /// <value>The mongo URL.</value>
        public MongoUrl MongoUrl
        {
            get
            {
                return this._url;
            }
        }

        /// <summary>
        /// Collections this instance.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns>IMongoQueryable&lt;T&gt;.</returns>
        public IMongoQueryable<T> Collection<T>()
        {
            return _database.GetCollection<T>(typeof(T).Name.ToLowerInvariant()).AsQueryable();
        }

        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                if (disposing)
                {
                    if (_client != null)
                    {
                        _client = null;
                    }

                    if (_database != null)
                    {
                        _database = null;
                    }

                    if (_url != null)
                    {
                        _url = null;
                    }
                }
            }

            disposed = true;
        }
    }
}
