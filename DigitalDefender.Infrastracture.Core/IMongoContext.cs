using MongoDB.Driver;
using MongoDB.Driver.Linq;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Interface IMongoContext
    /// </summary>
    public interface IMongoContext
    {
        /// <summary>
        /// Gets the database.
        /// </summary>
        /// <value>The database.</value>
        IMongoDatabase Database { get; }
        /// <summary>
        /// Gets the client.
        /// </summary>
        /// <value>The client.</value>
        IMongoClient Client { get; }
        /// <summary>
        /// Gets the mongo URL.
        /// </summary>
        /// <value>The mongo URL.</value>
        MongoUrl MongoUrl { get; }
        /// <summary>
        /// Collections this instance.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns>IMongoQueryable&lt;T&gt;.</returns>
        IMongoQueryable<T> Collection<T>();
    }
}
