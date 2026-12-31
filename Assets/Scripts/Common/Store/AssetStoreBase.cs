using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using VContainer.Unity;

namespace Common.Store
{
    public abstract class AssetStoreBase : IStartable, IDisposable
    {
        private readonly List<AsyncOperationHandle> _handles = new();
        private readonly UniTaskCompletionSource _loadedTcs = new();
        public UniTask Loaded => _loadedTcs.Task;

        protected abstract string AssetCategory { get; }

        public void Start()
        {
            LoadAssetsAsync().Forget();
        }

        private async UniTask LoadAssetsAsync()
        {
            try
            {
                await LoadAssetsCore();
                _loadedTcs.TrySetResult();
            }
            catch (Exception e)
            {
                Debug.LogError($"{AssetCategory}アセットのロードに失敗: {e}");
                _loadedTcs.TrySetException(e);
            }
        }

        protected abstract UniTask LoadAssetsCore();

        protected async UniTask<T> LoadAsync<T>(string address)
        {
            AsyncOperationHandle<T> handle = Addressables.LoadAssetAsync<T>(address);
            _handles.Add(handle);
            return await handle.ToUniTask();
        }

        public void Dispose()
        {
            foreach (AsyncOperationHandle handle in _handles)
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
