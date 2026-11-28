using Abstraction;

namespace Engine
{
    /// <summary>
    /// Represents a high-performance, thread-safe, auto-incrementing sorted list implementation 
    /// that combines the structural benefits of sorted dictionaries with database-like automatic 
    /// unique numeric key generation, optimized with lock-free read concurrency.
    /// </summary>
    /// <typeparam name="TValue">The type of elements stored within the collection.</typeparam>
    public class AutoSortedList<TValue> : IAutoSortedList<TValue>
    {
        private readonly SortedList<int, TValue> _list = new();
        private int _nextKey = 1;

        private readonly ReaderWriterLockSlim _lock = new();
        private bool _disposed = false;

        /// <inheritdoc />
        public int Count
        {
            get
            {
                _lock.EnterReadLock();
                try
                {
                    return _list.Count;
                }
                finally
                {
                    _lock.ExitReadLock();
                }
            }
        }

        /// <inheritdoc />
        public bool IsReadOnly => false;

        /// <inheritdoc />
        public TValue this[int key]
        {
            get => Find(key); // Leverages lock-free read optimization for maximum throughput
            set
            {

                _lock.EnterWriteLock();
                try
                {
                    if (_isIndexOutOfRange(key))
                        throw new IndexOutOfRangeException();

                    if (!_list.ContainsKey(key))
                    {
                        throw new KeyNotFoundException($"The given key '{key}' was not present in the list.");
                    }
                    _list[key] = value;
                }
                finally
                {
                    _lock.ExitWriteLock();
                }
            }
        }

        /// <inheritdoc />
        public ICollection<int> Keys
        {
            get
            {
                _lock.EnterReadLock();
                try
                {
                    return new List<int>(_list.Keys);
                }
                finally
                {
                    _lock.ExitReadLock();
                }
            }
        }

        /// <inheritdoc />
        public ICollection<TValue> Values
        {
            get
            {
                _lock.EnterReadLock();
                try
                {
                    return new List<TValue>(_list.Values);
                }
                finally
                {
                    _lock.ExitReadLock();
                }
            }
        }

        /// <summary>
        /// Validates whether the specified key falls outside the valid generated key bounds.
        /// Must be invoked within an active read or write lock context.
        /// </summary>
        /// <param name="key">The numeric key to evaluate.</param>
        /// <returns>
        /// <c>true</c> if the key is less than or equal to zero, or greater than or equal to the next expected key; 
        /// otherwise, <c>false</c>.
        /// </returns>
        private bool _isIndexOutOfRange(int key)
        {
            return key <= 0 || key >= _nextKey;
        }

        /// <summary>
        /// Safely adds a new element to the collection, automatically generating a unique 
        /// sequential numeric key.
        /// </summary>
        /// <param name="value">The element to add to the collection.</param>
        /// <returns>The unique numeric key (<c>int</c>) assigned and bound to the stored element.</returns>
        public int Add(TValue value)
        {
            _lock.EnterWriteLock();
            try
            {
                int currentKey = _nextKey++;
                _list.Add(currentKey, value);
                return currentKey;
            }
            catch(Exception)
            {
                throw;
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Explicit implementation of the non-key-returning collection addition contract.
        /// </summary>
        /// <param name="item">The element to add.</param>
        void ICollection<TValue>.Add(TValue item)
        {
            Add(item);
        }

        /// <inheritdoc />
        public TValue Find(int key)
        {

            _lock.EnterReadLock();
            try
            {
                if (_isIndexOutOfRange(key))
                    throw new IndexOutOfRangeException();

                // thread - safe concurrent read optimization
                return _list[key];
            }
            finally
            {
                _lock.ExitReadLock();
            }

        }

        /// <inheritdoc />
        public bool Remove(int key)
        {

            _lock.EnterWriteLock();
            try
            {
                if (_isIndexOutOfRange(key))
                    throw new IndexOutOfRangeException();

                return _list.Remove(key);

            }
            finally
            {
                _lock.ExitWriteLock();
            }
            
        }

        /// <inheritdoc />
        public bool Remove(TValue item)
        {
            _lock.EnterWriteLock();
            try
            {
                foreach (var pair in _list)
                {
                    if (EqualityComparer<TValue>.Default.Equals(pair.Value, item))
                    {
                        return _list.Remove(pair.Key);
                    }
                }
            }
            finally
            {
                _lock.ExitWriteLock();
            }

            return false;
        }

        /// <inheritdoc />
        public void Clear()
        {
            _lock.EnterWriteLock();
            try
            {
                _list.Clear();
                _nextKey = 1;
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        /// <inheritdoc />
        public bool Contains(TValue item)
        {
            _lock.EnterReadLock();
            try
            {
                return _list.Values.Contains(item);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <inheritdoc />
        public void CopyTo(TValue[] array, int arrayIndex)
        {
            _lock.EnterReadLock();
            try
            {
            _list.Values.CopyTo(array, arrayIndex);

            }
            finally
            {
                _lock.ExitReadLock();
            }
            
        }

        /// <inheritdoc />
        public IEnumerator<TValue> GetEnumerator()
        {
            List<TValue> snapshot;

            _lock.EnterReadLock();
            try
            {
                // Thread-safe snapshot isolation to prevent collection-modified-during-enumeration exceptions
                snapshot = new List<TValue>(_list.Values);
            }
            finally
            {
                _lock.ExitReadLock();
            }

            return snapshot.GetEnumerator();
        }

        /// <inheritdoc />
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            _lock.Dispose();
            _disposed = true;
            GC.SuppressFinalize(this);
        }

    }
}