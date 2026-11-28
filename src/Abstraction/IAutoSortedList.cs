namespace Abstraction
{
    /// <summary>
    /// Represents an architectural contract for an auto-incrementing sorted list, 
    /// combining the structural features of sorted dictionaries with database-like automatic 
    /// unique numeric key generation, supporting resource cleanup for thread-safe primitives.
    /// </summary>
    /// <typeparam name="TValue">The type of elements stored in the list.</typeparam>
    public interface IAutoSortedList<TValue> : ICollection<TValue>, IDisposable
    {
        /// <summary>
        /// Safely adds a new element to the list and automatically generates a unique 
        /// sequential numeric key for the added item.
        /// </summary>
        /// <param name="value">The value or element to add to the list. Cannot be null if the type is non-nullable.</param>
        /// <returns>The unique numeric key (<c>int</c>) that was assigned and bound to the stored element.</returns>
        /// <remarks>
        /// This method eliminates the need to specify keys manually, as the underlying infrastructure 
        /// handles the incremental sequence counter automatically.
        /// </remarks>
        new int Add(TValue value);

        /// <summary>
        /// Searches for and retrieves an element instantly using its specified numeric key, 
        /// utilizing lock-free optimization for reads.
        /// </summary>
        /// <param name="key">The unique numeric key of the element to search for.</param>
        /// <returns>The element (<typeparamref name="TValue"/>) matching the specified key.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the key does not exist in the list.</exception>
        TValue Find(int key);
    }
}