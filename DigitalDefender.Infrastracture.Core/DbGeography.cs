using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Linq.Expressions;

namespace DigitalDefender.Infrastructure.Core
{
    /// <summary>
    /// Class DbGeography.
    /// </summary>
    public class DbGeography
    {
        /// <summary>
        /// To the geo json point.
        /// </summary>
        /// <param name="latitude">The latitude.</param>
        /// <param name="longitude">The longitude.</param>
        /// <returns>GeoJsonPoint&lt;GeoJson2DGeographicCoordinates&gt;.</returns>
        public static GeoJsonPoint<GeoJson2DGeographicCoordinates> ToGeoJsonPoint(double longitude, double latitude)
        {
            //GeoJson.Point(new GeoJson2DGeographicCoordinates(longitude, latitude));
            return new GeoJsonPoint<GeoJson2DGeographicCoordinates>(new GeoJson2DGeographicCoordinates(longitude, latitude));
        }

        /// <summary>
        /// Nears the query.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="definition">The definition.</param>
        /// <param name="longitude">The longitude.</param>
        /// <param name="latitude">The latitude.</param>
        /// <param name="distance">The distance.</param>
        /// <returns>FilterDefinition&lt;T&gt;.</returns>
        public static FilterDefinition<T> NearQuery<T>(FieldDefinition<T> definition, double longitude, double latitude, double distance)
        {
            var point = GeoJson.Point(GeoJson.Geographic(longitude, latitude));
            return new FilterDefinitionBuilder<T>().Near(definition, point, maxDistance: distance);
        }

        /// <summary>
        /// Nears the query.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="expression">The expression.</param>
        /// <param name="longitude">The longitude.</param>
        /// <param name="latitude">The latitude.</param>
        /// <param name="distance">The distance.</param>
        /// <returns>FilterDefinition&lt;T&gt;.</returns>
        public static FilterDefinition<T> NearQuery<T>(Expression<Func<T, object>> expression, double longitude, double latitude, double distance)
        {
            var point = GeoJson.Point(GeoJson.Geographic(longitude, latitude));
            return new FilterDefinitionBuilder<T>().Near(expression, point, maxDistance: distance);
        }

        /// <summary>
        /// Distances the specified latitude1.
        /// </summary>
        /// <param name="Latitude1">The latitude1.</param>
        /// <param name="Longitude1">The longitude1.</param>
        /// <param name="Latitude2">The latitude2.</param>
        /// <param name="Longitude2">The longitude2.</param>
        /// <returns>System.Double.</returns>
        public static double Distance(double Latitude1, double Longitude1, double Latitude2, double Longitude2)
        {
            double R = 6371.0;          // R is earth radius.
            double dLat = ToRadian(Latitude2 - Latitude1);
            double dLon = ToRadian(Longitude2 - Longitude1);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(ToRadian(Latitude1)) * Math.Cos(ToRadian(Latitude2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
            double d = R * c;

            return d;
        }

        /// <summary>
        /// To the radian.
        /// </summary>
        /// <param name="val">The value.</param>
        /// <returns>System.Double.</returns>
        private static double ToRadian(double val)
        {
            return (Math.PI / 180) * val;
        }
    }
}
