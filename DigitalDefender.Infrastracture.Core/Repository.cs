using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Polly;
using Polly.Retry;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// repository implementation for mongo
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Repository<T> : IRepository<T>
        where T : IEntity
    {
        /// <summary>
        /// The database
        /// </summary>
        private readonly IMongoDatabase _database;

        #region MongoSpecific

        /// <summary>
        /// Initializes a new instance of the <see cref="Repository{T}"/> class.
        /// </summary>
        /// <param name="database">The database.</param>
        public Repository(IMongoDatabase database)
        {
            this._database = database;
            Collection = database.GetCollection<T>(typeof(T).Name.ToLowerInvariant());
        }

        /// <summary>
        /// mongo collection
        /// </summary>
        public IMongoCollection<T> Collection
        {
            get; private set;
        }

        /// <summary>
        /// filter for collection
        /// </summary>
        public FilterDefinitionBuilder<T> Filter
        {
            get
            {
                return Builders<T>.Filter;
            }
        }

        /// <summary>
        /// projector for collection
        /// </summary>
        public ProjectionDefinitionBuilder<T> Project
        {
            get
            {
                return Builders<T>.Projection;
            }
        }

        /// <summary>
        /// updater for collection
        /// </summary>
        public UpdateDefinitionBuilder<T> Updater
        {
            get
            {
                return Builders<T>.Update;
            }
        }

        private IFindFluent<T, T> Query(FilterDefinition<T> filter)
        {
            return Collection.Find(filter);
        }

        private IFindFluent<T, T> Query(FilterDefinition<T> filter, int pageIndex, int size)
        {
            IFindFluent<T, T> query = null;

            if (pageIndex > 0)
                query = Collection.Find(filter).Skip((pageIndex - 1) * size).Limit(size);
            else
                query = Collection.Find(filter).Limit(size);

            return query;
        }

        private IFindFluent<T, T> Query(FilterDefinition<T> filter, SortDefinition<T> sort, int pageIndex, int size)
        {
            IFindFluent<T, T> query = null;

            if (pageIndex > 0)
                query = Collection.Find(filter).Sort(sort).Skip((pageIndex - 1) * size).Limit(size);
            else
                query = Collection.Find(filter).Sort(sort).Limit(size);

            return query;
        }

        private IFindFluent<T, T> Query(FilterDefinition<T> filter, Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            IFindFluent<T, T> query = null;

            if (pageIndex > 0)
                query = Collection.Find(filter).Skip((pageIndex - 1) * size).Limit(size);
            else
                query = Collection.Find(filter).Limit(size);

            return (isDescending ? query.SortByDescending(order) : query.SortBy(order));
        }

        private IFindFluent<T, T> Query(Expression<Func<T, bool>> filter)
        {
            return Collection.Find(filter);
        }

        private IFindFluent<T, T> Query()
        {
            return Collection.Find(Filter.Empty);
        }

        #endregion Mongo Specific

        /// <summary>
        /// Existses this instance.
        /// </summary>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        public bool Exists()
        {
            bool exists = false;
            if (this._database != null)
            {
                var filter = new BsonDocument("name", typeof(T).Name);
                var collections = this._database.ListCollections(new ListCollectionsOptions { Filter = filter });
                exists = collections.Any();
            }
            return exists;
        }

        #region CRUD

        #region Delete

        /// <summary>
        /// delete entity
        /// </summary>
        /// <param name="entity">entity</param>
        public bool Delete(T entity)
        {
            return Delete(entity.Id);
        }

        /// <summary>
        /// delete entity
        /// </summary>
        /// <param name="entity">entity</param>
        public Task<bool> DeleteAsync(T entity)
        {
            return Task.Run(() =>
            {
                return Delete(entity);
            });
        }

        /// <summary>
        /// delete by id
        /// </summary>
        /// <param name="id">id</param>
        public virtual bool Delete(string id)
        {
            return Retry(() =>
            {
                return Collection.DeleteOne(i => i.Id == id).IsAcknowledged;
            });
        }

        /// <summary>
        /// delete by id
        /// </summary>
        /// <param name="id">id</param>
        public virtual Task<bool> DeleteAsync(string id)
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return Delete(id);
                });
            });
        }

        /// <summary>
        /// delete items with filter
        /// </summary>
        /// <param name="filter">expression filter</param>
        public bool Delete(Expression<Func<T, bool>> filter)
        {
            return Retry(() =>
            {
                return Collection.DeleteMany(filter).IsAcknowledged;
            });
        }

        /// <summary>
        /// delete items with filter
        /// </summary>
        /// <param name="filter">expression filter</param>
        public Task<bool> DeleteAsync(Expression<Func<T, bool>> filter)
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return Delete(filter);
                });
            });
        }

        /// <summary>
        /// delete all documents
        /// </summary>
        public virtual bool DeleteAll()
        {
            return Retry(() =>
            {
                return Collection.DeleteMany(Filter.Empty).IsAcknowledged;
            });
        }

        /// <summary>
        /// delete all documents
        /// </summary>
        public virtual Task<bool> DeleteAllAsync()
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return DeleteAll();
                });
            });
        }
        #endregion Delete

        #region Random

        public virtual IEnumerable<T> Random(FilterDefinition<T> filter)
        {
            var pipeline = new BsonDocument[]
              {
                    BsonDocument.Parse("{ $match: " + filter.RenderToBsonDocument().ToJson() + " }"),
                    BsonDocument.Parse("{ $sample: { size: 1 } }")
              };
            return Collection.Aggregate<T>(pipeline).ToEnumerable();
            //return Collection.AsQueryable().Sample(1).ToEnumerable();
        }

        #endregion

        #region Find
        /// <summary>
        /// find entities
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>collection of entity</returns>
        public virtual IEnumerable<T> Find(FilterDefinition<T> filter)
        {
            return Query(filter).ToEnumerable();
        }

        /// <summary>
        /// Finds the specified filter.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <returns>IEnumerable&lt;T&gt;.</returns>
        public virtual IEnumerable<T> Find(FilterDefinition<T> filter, int pageIndex, int size)
        {
            return Query(filter, pageIndex, size).ToEnumerable();
        }

        public virtual IEnumerable<T> Find(FilterDefinition<T> filter, SortDefinition<T> sort, int pageIndex, int size)
        {
            return Query(filter, sort, pageIndex, size).ToEnumerable();
        }

        /// <summary>
        /// Finds the specified filter.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="order">The order.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <param name="isDescending">if set to <c>true</c> [is descending].</param>
        /// <returns>IEnumerable&lt;T&gt;.</returns>
        public virtual IEnumerable<T> Find(FilterDefinition<T> filter, Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            return Query(filter, order, pageIndex, size, isDescending).ToEnumerable();
        }

        /// <summary>
        /// find entities
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>collection of entity</returns>
        public virtual IEnumerable<T> Find(Expression<Func<T, bool>> filter)
        {
            return Query(filter).ToEnumerable();
        }

        /// <summary>
        /// find entities with paging
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <returns>collection of entity</returns>
        public IEnumerable<T> Find(Expression<Func<T, bool>> filter, int pageIndex, int size)
        {
            return Find(filter, i => i.Id, pageIndex, size);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <returns>IFindFluent&lt;T, T&gt;.</returns>
        public IFindFluent<T, T> FindAsQueryAble(FilterDefinition<T> filter)
        {
            return Query(filter);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <returns>IFindFluent&lt;T, T&gt;.</returns>
        public IFindFluent<T, T> FindAsQueryAble(Expression<Func<T, bool>> filter)
        {
            return Query(filter);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(FilterDefinition<T> filter, ProjectionDefinition<T> projection)
        {
            return Query(filter).Project(projection);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(Expression<Func<T, bool>> filter, ProjectionDefinition<T> projection)
        {
            return Query(filter).Project(projection);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(FilterDefinition<T> filter, ProjectionDefinition<T> projection, int pageIndex, int size)
        {
            if (pageIndex > 0)
                return Query(filter).Project(projection).Skip((pageIndex - 1) * size).Limit(size);
            else
                return Query(filter).Project(projection).Limit(size);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(Expression<Func<T, bool>> filter, ProjectionDefinition<T> projection, int pageIndex, int size)
        {
            if (pageIndex > 0)
                return Query(filter).Project(projection).Skip((pageIndex - 1) * size).Limit(size);
            else
                return Query(filter).Project(projection).Limit(size);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="order">The order.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(FilterDefinition<T> filter, ProjectionDefinition<T> projection, Expression<Func<T, object>> order, int pageIndex, int size)
        {
            return FindAsQueryAble(filter, projection, order, pageIndex, size, false);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="order">The order.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(Expression<Func<T, bool>> filter, ProjectionDefinition<T> projection, Expression<Func<T, object>> order, int pageIndex, int size)
        {
            return FindAsQueryAble(filter, projection, order, pageIndex, size, false);
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="order">The order.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <param name="isDescending">if set to <c>true</c> [is descending].</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(FilterDefinition<T> filter, ProjectionDefinition<T> projection, Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            IFindFluent<T, BsonDocument> query = null;

            if (pageIndex > 0)
                query = Query(filter).Project(projection).Skip((pageIndex - 1) * size).Limit(size);
            else
                query = Query(filter).Project(projection).Limit(size);

            return (isDescending ? query.SortByDescending(order) : query.SortBy(order));
        }

        /// <summary>
        /// Finds as query able.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="projection">The projection.</param>
        /// <param name="order">The order.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="size">The size.</param>
        /// <param name="isDescending">if set to <c>true</c> [is descending].</param>
        /// <returns>IFindFluent&lt;T, BsonDocument&gt;.</returns>
        public IFindFluent<T, BsonDocument> FindAsQueryAble(Expression<Func<T, bool>> filter, ProjectionDefinition<T> projection, Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            IFindFluent<T, BsonDocument> query = null;

            if (pageIndex > 0)
                query = Query(filter).Project(projection).Skip((pageIndex - 1) * size).Limit(size);
            else
                query = Query(filter).Project(projection).Limit(size);

            return (isDescending ? query.SortByDescending(order) : query.SortBy(order));
        }

        /// <summary>
        /// find entities with paging and ordering
        /// default ordering is descending
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <returns>collection of entity</returns>
        public IEnumerable<T> Find(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order, int pageIndex, int size)
        {
            return Find(filter, order, pageIndex, size, false);
        }

        /// <summary>
        /// find entities with paging and ordering in direction
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <param name="isDescending">ordering direction</param>
        /// <returns>collection of entity</returns>
        public virtual IEnumerable<T> Find(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            return Retry(() =>
            {
                IFindFluent<T, T> query = null;

                if (pageIndex > 0)
                    query = Query(filter).Skip((pageIndex - 1) * size).Limit(size);
                else
                    query = Query(filter).Limit(size);

                return (isDescending ? query.SortByDescending(order) : query.SortBy(order)).ToEnumerable();
            });
        }

        #endregion Find

        #region FindAll

        /// <summary>
        /// fetch all items in collection
        /// </summary>
        /// <returns>collection of entity</returns>
        public virtual IEnumerable<T> FindAll()
        {
            return Retry(() =>
            {
                return Query().ToEnumerable();
            });
        }

        /// <summary>
        /// fetch all items in collection with paging
        /// </summary>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <returns>collection of entity</returns>
        public IEnumerable<T> FindAll(int pageIndex, int size)
        {
            return FindAll(i => i.Id, pageIndex, size);
        }

        /// <summary>
        /// fetch all items in collection with paging and ordering
        /// default ordering is descending
        /// </summary>
        /// <param name="order">ordering parameters</param>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <returns>collection of entity</returns>
        public IEnumerable<T> FindAll(Expression<Func<T, object>> order, int pageIndex, int size)
        {
            return FindAll(order, pageIndex, size, false);
        }

        /// <summary>
        /// fetch all items in collection with paging and ordering in direction
        /// </summary>
        /// <param name="order">ordering parameters</param>
        /// <param name="pageIndex">page index, based on 0</param>
        /// <param name="size">number of items in page</param>
        /// <param name="isDescending">ordering direction</param>
        /// <returns>collection of entity</returns>
        public virtual IEnumerable<T> FindAll(Expression<Func<T, object>> order, int pageIndex, int size, bool isDescending)
        {
            return Retry(() =>
            {
                var query = Query().Skip(pageIndex * size).Limit(size);
                return (isDescending ? query.SortByDescending(order) : query.SortBy(order)).ToEnumerable();
            });
        }

        #endregion FindAll

        #region First

        /// <summary>
        /// get first item in collection
        /// </summary>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T First()
        {
            return FindAll(i => i.Id, 0, 1, false).FirstOrDefault();
        }

        /// <summary>
        /// get first item in query
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T First(FilterDefinition<T> filter)
        {
            return Find(filter).FirstOrDefault();
        }

        /// <summary>
        /// get first item in query
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T First(Expression<Func<T, bool>> filter)
        {
            return First(filter, i => i.Id);
        }

        /// <summary>
        /// get first item in query with order
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T First(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order)
        {
            return First(filter, order, false);
        }

        /// <summary>
        /// get first item in query with order and direction
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <param name="isDescending">ordering direction</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T First(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order, bool isDescending)
        {
            return Find(filter, order, 0, 1, isDescending).FirstOrDefault();
        }

        #endregion First

        #region Get

        /// <summary>
        /// get by id
        /// </summary>
        /// <param name="id">id value</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public virtual T Get(string id)
        {
            return Retry(() =>
            {
                return Find(i => i.Id == id).FirstOrDefault();
            });
        }

        #endregion Get

        #region Insert

        /// <summary>
        /// insert entity
        /// </summary>
        /// <param name="entity">entity</param>
        public virtual void Insert(T entity)
        {
            Retry(() =>
            {
                Collection.InsertOne(entity);
                return true;
            });
        }

        /// <summary>
        /// insert entity
        /// </summary>
        /// <param name="entity">entity</param>
        public virtual Task InsertAsync(T entity)
        {
            return Retry(() =>
            {
                return Collection.InsertOneAsync(entity);
            });
        }

        /// <summary>
        /// insert entity collection
        /// </summary>
        /// <param name="entities">collection of entities</param>
        public virtual void Insert(IEnumerable<T> entities)
        {
            Retry(() =>
            {
                Collection.InsertMany(entities);
                return true;
            });
        }

        /// <summary>
        /// insert entity collection
        /// </summary>
        /// <param name="entities">collection of entities</param>
        public virtual Task InsertAsync(IEnumerable<T> entities)
        {
            return Retry(() =>
            {
                return Collection.InsertManyAsync(entities);
            });
        }
        #endregion Insert

        #region Last

        /// <summary>
        /// get first item in collection
        /// </summary>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T Last()
        {
            return FindAll(i => i.Id, 0, 1, false).FirstOrDefault();
        }

        /// <summary>
        /// get last item in query
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T Last(FilterDefinition<T> filter)
        {
            return Query(filter).SortByDescending(i => i.Id).FirstOrDefault();
        }

        /// <summary>
        /// get last item in query
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T Last(Expression<Func<T, bool>> filter)
        {
            return Last(filter, i => i.Id);
        }

        /// <summary>
        /// get last item in query with order
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T Last(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order)
        {
            return Last(filter, order, false);
        }

        /// <summary>
        /// get last item in query with order and direction
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <param name="order">ordering parameters</param>
        /// <param name="isDescending">ordering direction</param>
        /// <returns>entity of <typeparamref name="T"/></returns>
        public T Last(Expression<Func<T, bool>> filter, Expression<Func<T, object>> order, bool isDescending)
        {
            return First(filter, order, !isDescending);
        }

        #endregion Last

        #region Replace

        /// <summary>
        /// replace an existing entity
        /// </summary>
        /// <param name="entity">entity</param>
        public virtual bool Replace(T entity)
        {
            return Retry(() =>
            {
                return Collection.ReplaceOne(i => i.Id == entity.Id, entity).IsAcknowledged;
            });
        }

        /// <summary>
        /// replace an existing entity
        /// </summary>
        /// <param name="entity">entity</param>
        public virtual Task<bool> ReplaceAsync(T entity)
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return Replace(entity);
                });
            });
        }

        /// <summary>
        /// replace collection of entities
        /// </summary>
        /// <param name="entities">collection of entities</param>
        public void Replace(IEnumerable<T> entities)
        {
            foreach (T entity in entities)
            {
                Replace(entity);
            }
        }

        #endregion Replace

        #region Update

        /// <summary>
        /// update a property field in an entity
        /// </summary>
        /// <typeparam name="TField">field type</typeparam>
        /// <param name="entity">entity</param>
        /// <param name="field">field</param>
        /// <param name="value">new value</param>
        /// <returns>true if successful, otherwise false</returns>
        public bool Update<TField>(T entity, Expression<Func<T, TField>> field, TField value)
        {
            return Update(entity, Updater.Set(field, value));
        }

        /// <summary>
        /// update a property field in an entity
        /// </summary>
        /// <typeparam name="TField">field type</typeparam>
        /// <param name="entity">entity</param>
        /// <param name="field">field</param>
        /// <param name="value">new value</param>
        public Task<bool> UpdateAsync<TField>(T entity, Expression<Func<T, TField>> field, TField value)
        {
            return Task.Run(() =>
            {
                return Update(entity, Updater.Set(field, value));
            });
        }

        /// <summary>
        /// update an entity with updated fields
        /// </summary>
        /// <param name="id">id</param>
        /// <param name="updates">updated field(s)</param>
        /// <returns>true if successful, otherwise false</returns>
        public virtual bool Update(string id, params UpdateDefinition<T>[] updates)
        {
            return Update(Filter.Eq(i => i.Id, id), updates);
        }

        /// <summary>
        /// update an entity with updated fields
        /// </summary>
        /// <param name="id">id</param>
        /// <param name="updates">updated field(s)</param>
        public virtual Task<bool> UpdateAsync(string id, params UpdateDefinition<T>[] updates)
        {
            return Task.Run(() =>
            {
                return Update(Filter.Eq(i => i.Id, id), updates);
            });
        }

        /// <summary>
        /// update an entity with updated fields
        /// </summary>
        /// <param name="entity">entity</param>
        /// <param name="updates">updated field(s)</param>
        /// <returns>true if successful, otherwise false</returns>
        public virtual bool Update(T entity, params UpdateDefinition<T>[] updates)
        {
            return Update(entity.Id, updates);
        }

        /// <summary>
        /// update an entity with updated fields
        /// </summary>
        /// <param name="entity">entity</param>
        /// <param name="updates">updated field(s)</param>
        public virtual Task<bool> UpdateAsync(T entity, params UpdateDefinition<T>[] updates)
        {
            return Task.Run(() =>
            {
                return Update(entity.Id, updates);
            });
        }

        /// <summary>
        /// update a property field in entities
        /// </summary>
        /// <typeparam name="TField">field type</typeparam>
        /// <param name="filter">filter</param>
        /// <param name="field">field</param>
        /// <param name="value">new value</param>
        /// <returns>true if successful, otherwise false</returns>
        public bool Update<TField>(FilterDefinition<T> filter, Expression<Func<T, TField>> field, TField value)
        {
            return Update(filter, Updater.Set(field, value));
        }

        /// <summary>
        /// update a property field in entities
        /// </summary>
        /// <typeparam name="TField">field type</typeparam>
        /// <param name="filter">filter</param>
        /// <param name="field">field</param>
        /// <param name="value">new value</param>
        public Task<bool> UpdateAsync<TField>(FilterDefinition<T> filter, Expression<Func<T, TField>> field, TField value)
        {
            return Task.Run(() =>
            {
                return Update(filter, Updater.Set(field, value));
            });
        }

        /// <summary>
        /// update found entities by filter with updated fields
        /// </summary>
        /// <param name="filter">collection filter</param>
        /// <param name="updates">updated field(s)</param>
        /// <returns>true if successful, otherwise false</returns>
        public bool Update(FilterDefinition<T> filter, params UpdateDefinition<T>[] updates)
        {
            return Retry(() =>
            {
                //var update = Updater.Combine(updates).CurrentDate(i => i.ModifiedOn);
                var update = Updater.Combine(updates);
                return Collection.UpdateMany(filter, update).IsAcknowledged;
            });
        }

        /// <summary>
        /// update found entities by filter with updated fields
        /// </summary>
        /// <param name="filter">collection filter</param>
        /// <param name="updates">updated field(s)</param>
        public Task<bool> UpdateAsync(FilterDefinition<T> filter, params UpdateDefinition<T>[] updates)
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return Update(filter, updates);
                });
            });
        }

        /// <summary>
        /// Updates the specified filter.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="update">The update.</param>
        /// <param name="options">The options.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        public bool Update(FilterDefinition<T> filter, UpdateDefinition<T> update, UpdateOptions options)
        {
            return Retry(() =>
            {
                return Collection.UpdateMany(filter, update, options).IsAcknowledged;
            });
        }

        /// <summary>
        /// update found entities by filter with updated fields
        /// </summary>
        /// <param name="filter">collection filter</param>
        /// <param name="updates">updated field(s)</param>
        /// <returns>true if successful, otherwise false</returns>
        public bool Update(Expression<Func<T, bool>> filter, params UpdateDefinition<T>[] updates)
        {
            return Retry(() =>
            {
                //var update = Updater.Combine(updates).CurrentDate(i => i.ModifiedOn);
                var update = Updater.Combine(updates);
                return Collection.UpdateMany(filter, update).IsAcknowledged;
            });
        }

        /// <summary>
        /// update found entities by filter with updated fields
        /// </summary>
        /// <param name="filter">collection filter</param>
        /// <param name="updates">updated field(s)</param>
        public Task<bool> UpdateAsync(Expression<Func<T, bool>> filter, params UpdateDefinition<T>[] updates)
        {
            return Retry(() =>
            {
                return Task.Run(() =>
                {
                    return Update(filter, updates);
                });
            });
        }

        /// <summary>
        /// Updates the specified filter.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="update">The update.</param>
        /// <param name="options">The options.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        public bool Update(Expression<Func<T, bool>> filter, UpdateDefinition<T> update, UpdateOptions options)
        {
            return Retry(() =>
            {
                return Collection.UpdateMany(filter, update, options).IsAcknowledged;
            });
        }

        #endregion Update

        #endregion CRUD

        #region Utils

        /// <summary>
        /// validate if filter result exists
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>true if exists, otherwise false</returns>
        public bool Any(Expression<Func<T, bool>> filter)
        {
            return Retry(() =>
            {
                return First(filter) != null;
            });
        }

        #region Count
        /// <summary>
        /// get number of filtered documents
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>number of documents</returns>
        public long Count(Expression<Func<T, bool>> filter)
        {
            return Retry(() =>
            {
                return Collection.Count(filter);
            });
        }

        /// <summary>
        /// get number of filtered documents
        /// </summary>
        /// <param name="filter">expression filter</param>
        /// <returns>number of documents</returns>
        public Task<long> CountAsync(Expression<Func<T, bool>> filter)
        {
            return Retry(() =>
            {
                return Collection.CountAsync(filter);
            });
        }

        /// <summary>
        /// get number of documents in collection
        /// </summary>
        /// <returns>number of documents</returns>
        public long Count()
        {
            return Retry(() =>
            {
                return Collection.Count(Filter.Empty);
            });
        }

        /// <summary>
        /// get number of documents in collection
        /// </summary>
        /// <returns>number of documents</returns>
        public Task<long> CountAsync()
        {
            return Retry(() =>
            {
                return Collection.CountAsync(Filter.Empty);
            });
        }

        #endregion Count

        #endregion Utils

        #region RetryPolicy

        /// <summary>
        /// retry operation for three times if IOException occurs
        /// </summary>
        /// <typeparam name="TResult">return type</typeparam>
        /// <param name="action">action</param>
        /// <returns>action result</returns>
        /// <example>
        /// return Retry(() => 
        /// { 
        ///     do_something;
        ///     return something;
        /// });
        /// </example>
        protected virtual TResult Retry<TResult>(Func<TResult> action)
        {
            return RetryPolicy
                .Handle<MongoConnectionException>(i => i.InnerException.GetType() == typeof(IOException) ||
                                                       i.InnerException.GetType() == typeof(SocketException))
                .Retry(3)
                .Execute(action);
        }

        #endregion
    }
}