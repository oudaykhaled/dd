using MongoDB.Driver;
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DigitalDefender.Infrastructure.Core
{
    public class UnitOfWork<TContext> : IDisposable, IUnitOfWork<TContext> where TContext : IMongoContext
    {
        /// <summary>
        /// The disposed
        /// </summary>
        private bool disposed = false;
        /// <summary>
        /// The repositories cache
        /// </summary>
        private Dictionary<Type, object> repositories;

        /// <summary>
        /// The client session handle
        /// </summary>
        private IClientSessionHandle clientSessionHandle;
        private readonly TContext _context;

        /// <summary>
        /// Gets the context.
        /// </summary>
        /// <value>The context.</value>
        public TContext Context
        {
            get
            {
                return this._context;
            }
        }

        /// <summary>
        /// Gets the transaction.
        /// </summary>
        /// <value>The transaction.</value>
        public IClientSessionHandle Transaction
        {
            get
            {
                if (this._context.Client != null)
                    clientSessionHandle = this._context.Client.StartSession();
                return clientSessionHandle;
            }
        }

        public UnitOfWork(TContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Creates the database.
        /// </summary>
        /// <param name="dbname">The dbname.</param>
        /// <returns>IMongoDatabase.</returns>
        public IMongoDatabase CreateDatabase(string dbname)
        {
            return this._context.Client.GetDatabase(dbname);
        }

        /// <summary>
        /// Databases the exists.
        /// </summary>
        /// <param name="dbname">The dbname.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        public bool DatabaseExists(string dbname)
        {
            bool exists = false;

            if (this._context != null && this._context.Client != null)
            {
                var dbCollection = this._context.Client.ListDatabaseNames().ToList();
                if (dbCollection != null && dbCollection.Count > 0)
                {
                    exists = dbCollection.Where(x => x.ToLower() == dbname.ToLower()).Count() > 0;
                }
            }

            return exists;
        }

        /// <summary>
        /// Gets the repository.
        /// </summary>
        /// <typeparam name="TEntity">The type of the t entity.</typeparam>
        /// <returns>IRepository&lt;TEntity, TModel&gt;.</returns>
        public IRepository<TEntity> GetRepository<TEntity>()
            where TEntity : IEntity
        {
            if (repositories == null)
            {
                repositories = new Dictionary<Type, object>();
            }

            var type = typeof(TEntity);
            if (!repositories.ContainsKey(type))
            {
                if (this.clientSessionHandle != null)
                    repositories[type] = new Repository<TEntity>(this.clientSessionHandle.Client.GetDatabase(this._context.MongoUrl.DatabaseName));
                else
                    repositories[type] = new Repository<TEntity>(this._context.Database);
            }
            else
            {
                if (this.clientSessionHandle != null)
                {
                    repositories[type] = new Repository<TEntity>(this.clientSessionHandle.Client.GetDatabase(this._context.MongoUrl.DatabaseName));
                }
            }

            return (IRepository<TEntity>)repositories[type];
        }

        /// <summary>
        /// Collections this instance.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns>IMongoQueryable&lt;T&gt;.</returns>
        public IMongoQueryable<T> Collection<T>()
        {
            return this._context.Collection<T>();
        }

        /// <summary>
        /// Disposes this instance.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        /// <param name="disposing">The disposing.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                if (disposing)
                {
                    // clear repositories
                    if (this.repositories != null)
                    {
                        this.repositories.Clear();
                    }
                }
            }

            disposed = true;
        }
    }
}
