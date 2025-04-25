using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Entity wrapper for non-edittable models
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Entity<T> : Entity
    {
        /// <summary>
        /// Generic content
        /// </summary>
        public T Content { get; set; }
    }

    /// <summary>
    /// mongo entity
    /// </summary>
    [BsonIgnoreExtraElements(Inherited = true)]
    public class Entity : IEntity
    {
        private DateTime _createdOn;

        /// <summary>
        /// Constructor, assigns new id
        /// </summary>
        public Entity()
        {
            Id = ObjectId.GenerateNewId().ToString();
            Identity = Id;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Entity"/> class.
        /// </summary>
        /// <param name="id">The identifier.</param>
        public Entity(string id)
        {
            Id = id;
            Identity = Id;
        }

        /// <summary>
        /// id in string format
        /// </summary>
        [BsonElement(Order = 0)]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        /// <summary>
        /// Gets or sets the identity.
        /// </summary>
        /// <value>The identity.</value>
        public string Identity { get; set; }

        /// <summary>
        /// create date
        /// </summary>
        [BsonElement("CreatedOn", Order = 1)]
        public DateTime CreatedOn
        {
            get
            {
                if (_createdOn == DateTime.MinValue)
                    _createdOn = ObjectId.CreationTime;
                return _createdOn;
            }
            set
            {
                _createdOn = value;
            }
        }

        /// <summary>
        /// modify date
        /// </summary>
        [BsonElement("ModifiedOn", Order = 2)]
        public DateTime? ModifiedOn { get; set; }

        /// <summary>
        /// id in objectId format
        /// </summary>
        public ObjectId ObjectId => ObjectId.Parse(Id);

    }
}