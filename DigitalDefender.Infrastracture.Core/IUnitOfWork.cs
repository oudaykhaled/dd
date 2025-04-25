using MongoDB.Driver;
using System;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Interface IUnitOfWork
    /// </summary>
    /// <typeparam name="TContext">The type of the t context.</typeparam>
    public interface IUnitOfWork<TContext> : IUnitOfWork where TContext : IMongoContext
    {
        /// <summary>
        /// Gets the database context.
        /// </summary>
        /// <value>The database context.</value>
        TContext Context { get; }
    }

    /// <summary>
    /// Interface IUnitOfWork
    /// </summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// Gets the transaction.
        /// </summary>
        /// <value>The transaction.</value>
        IClientSessionHandle Transaction { get; }
        /// <summary>
        /// Gets the repository.
        /// </summary>
        /// <typeparam name="TEntity">The type of the t entity.</typeparam>
        /// <returns>IRepository&lt;TEntity, TModel&gt;.</returns>
        IRepository<TEntity> GetRepository<TEntity>()
            where TEntity : IEntity;
        /// <summary>
        /// Databases the exists.
        /// </summary>
        /// <param name="dbname">The dbname.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        bool DatabaseExists(string dbname);
        /// <summary>
        /// Creates the database.
        /// </summary>
        /// <param name="dbname">The dbname.</param>
        /// <returns>IMongoDatabase.</returns>
        IMongoDatabase CreateDatabase(string dbname);
    }
}
