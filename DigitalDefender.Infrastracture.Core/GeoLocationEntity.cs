using MongoDB.Driver.GeoJsonObjectModel;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Class GeoLocationEntity.
    /// </summary>
    /// <seealso cref="DigitalDefender.Infrastructure.Core.Entity" />
    public class GeoLocationEntity : Entity
    {
        /// <summary>
        /// Gets or sets the location.
        /// </summary>
        /// <value>The location.</value>
        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }
    }
}
