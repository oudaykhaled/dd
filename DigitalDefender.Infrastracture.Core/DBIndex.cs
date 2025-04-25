using MongoDB.Driver;
using System;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Class DBIndex.
    /// </summary>
    public class DBIndex
    {

        public DBIndex()
        {
        }

        /// <summary>
        /// Creates the index.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="database">The database.</param>
        /// <param name="fieldDefinition">The field definition.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Task&lt;System.String&gt;.</returns>
        public async Task<string> CreateIndex<T>(IMongoDatabase database, Expression<Func<T, object>> expression, CancellationToken cancellationToken = default(CancellationToken))
        {
            var notificationLogBuilder = Builders<T>.IndexKeys;
            CreateIndexOptions createIndexOptions = new CreateIndexOptions();
            createIndexOptions.Background = true;
            createIndexOptions.Name = GetMemberName(expression.Body);
            var indexModel = new CreateIndexModel<T>(notificationLogBuilder.Ascending(expression), options: createIndexOptions);
            string name = typeof(T).Name.ToLowerInvariant();

            return await database.GetCollection<T>(name).Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Creates the index.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="database">The database.</param>
        /// <param name="fieldDefinition">The field definition.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Task&lt;System.String&gt;.</returns>
        public async Task<string> CreateIndex<T>(IMongoDatabase database, FieldDefinition<T> fieldDefinition, CancellationToken cancellationToken = default(CancellationToken))
        {
            var notificationLogBuilder = Builders<T>.IndexKeys;
            CreateIndexOptions createIndexOptions = new CreateIndexOptions();
            createIndexOptions.Background = true;
            var indexModel = new CreateIndexModel<T>(notificationLogBuilder.Ascending(fieldDefinition));

            string name = typeof(T).Name.ToLowerInvariant();

            return await database.GetCollection<T>(name).Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
        }

        public async Task<string> CreateIndex<T>(IMongoDatabase database, string definition, CancellationToken cancellationToken = default(CancellationToken))
        {
            var notificationLogBuilder = Builders<T>.IndexKeys;
            CreateIndexOptions createIndexOptions = new CreateIndexOptions();
            createIndexOptions.Background = true;
            IndexKeysDefinition<T> keys = "{ \"" + definition + "\": 1 }";
            var indexModel = new CreateIndexModel<T>(keys);
            string name = typeof(T).Name.ToLowerInvariant();

            return await database.GetCollection<T>(name).Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Gets the name of the member.
        /// </summary>
        /// <param name="expression">The expression.</param>
        /// <returns>System.String.</returns>
        private static string GetMemberName(Expression expression)
        {
            if (expression == null)
            {
                return string.Empty;
            }

            if (expression is MemberExpression)
            {
                // Reference type property or field
                var memberExpression = (MemberExpression)expression;
                return memberExpression.Member.Name;
            }

            if (expression is MethodCallExpression)
            {
                // Reference type method
                var methodCallExpression = (MethodCallExpression)expression;
                return methodCallExpression.Method.Name;
            }

            if (expression is UnaryExpression)
            {
                // Property, field of method returning value type
                var unaryExpression = (UnaryExpression)expression;
                return GetMemberName(unaryExpression.Operand);
            }

            return string.Empty;
        }
    }
}
