using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Common.Store
{
    /// <summary>シーン固有Addressablesを所有し、シーンスコープ破棄時に解放する。</summary>
    public sealed class SceneAssetStore : IDisposable
    {
        private readonly Dictionary<string, AsyncOperationHandle> _handles = new();
        private bool _disposed;

        public async UniTask<T> LoadAsync<T>(string address, CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SceneAssetStore));
            }
            string key = $"{typeof(T).AssemblyQualifiedName}:{address}";
            if (_handles.TryGetValue(key, out AsyncOperationHandle existing) && existing.IsValid())
            {
                return await existing.Convert<T>().ToUniTask().AttachExternalCancellation(cancellationToken);
            }
            AsyncOperationHandle<T> handle = Addressables.LoadAssetAsync<T>(address);
            _handles.Add(key, handle);
            try
            {
                return await handle.ToUniTask().AttachExternalCancellation(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                if (_handles.Remove(key) && handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                throw;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            foreach (AsyncOperationHandle handle in _handles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            _handles.Clear();
        }
    }
}
