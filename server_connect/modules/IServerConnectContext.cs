using System;
using System.Collections.Generic;

namespace ServerConnect.Modules
{
    /// <summary>
    /// Interface for Wappler Server Connect context
    /// This interface is implemented by Wappler's Server Connect framework
    /// </summary>
    public interface IServerConnectContext
    {
        /// <summary>
        /// Parse a required option from the options dictionary
        /// </summary>
        /// <typeparam name="T">Type of the expected value</typeparam>
        /// <param name="options">Options dictionary</param>
        /// <param name="key">Option key</param>
        /// <param name="errorMessage">Error message if option is missing</param>
        /// <returns>The parsed value</returns>
        T ParseRequired<T>(IDictionary<string, object> options, string key, string errorMessage);

        /// <summary>
        /// Parse an optional option from the options dictionary with a default value
        /// </summary>
        /// <typeparam name="T">Type of the expected value</typeparam>
        /// <param name="options">Options dictionary</param>
        /// <param name="key">Option key</param>
        /// <param name="defaultValue">Default value if option is missing</param>
        /// <returns>The parsed value or default value</returns>
        T ParseOptional<T>(IDictionary<string, object> options, string key, T defaultValue);
    }

    /// <summary>
    /// Extension methods for parsing Server Connect options
    /// These can be used if Wappler doesn't provide the interface implementation
    /// </summary>
    public static class ServerConnectContextExtensions
    {
        public static T ParseRequired<T>(this IDictionary<string, object> options, string key, string errorMessage)
        {
            if (!options.ContainsKey(key) || options[key] == null)
            {
                throw new ArgumentException(errorMessage);
            }

            try
            {
                return (T)Convert.ChangeType(options[key], typeof(T));
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Invalid value for option '{key}': {ex.Message}");
            }
        }

        public static T ParseOptional<T>(this IDictionary<string, object> options, string key, T defaultValue)
        {
            if (!options.ContainsKey(key) || options[key] == null)
            {
                return defaultValue;
            }

            try
            {
                return (T)Convert.ChangeType(options[key], typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
    }
}
