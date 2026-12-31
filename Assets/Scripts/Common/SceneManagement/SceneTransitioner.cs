using System;
using System.Collections.Generic;
using System.Threading;
using Common.Transition;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

namespace Common.SceneManagement
{
    /// <summary>
    /// アクティブシーンを変更するクラス
    /// </summary>
    public sealed class SceneTransitioner : MonoBehaviour
    {
        private readonly SemaphoreSlim _gate = new(1, 1);

        // 「今走ってる遷移」を止めるためのCTS
        private CancellationTokenSource _runningCts;
        private TransitionPresenter _transitionPresenter;
        public bool IsTransitioning => _gate.CurrentCount == 0;

        [Inject]
        public void Construct(TransitionPresenter transitionPresenter)
        {
            _transitionPresenter = transitionPresenter;
        }

        // アクティブシーンを next に変更する
        // 複数同時に実行された場合は一番最後の処理のみ実行される
        public async UniTask RunCoveredAsync(Action action, CancellationToken cancellationToken = default, float? coverSeconds = null, float holdSeconds = 0f, float? revealSeconds = null, bool unscaled = false)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }
            if (!float.IsFinite(holdSeconds) || holdSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(holdSeconds));
            }
            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, destroyCancellationToken);
            await _gate.WaitAsync(linked.Token);
            try
            {
                try
                {
                    await _transitionPresenter.CoverAsync(coverSeconds, unscaled);
                    linked.Token.ThrowIfCancellationRequested();
                    action();
                    if (holdSeconds > 0f)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(holdSeconds), ignoreTimeScale: unscaled, cancellationToken: linked.Token);
                    }
                }
                finally
                {
                    if (this != null)
                    {
                        await _transitionPresenter.RevealAsync(revealSeconds, unscaled);
                    }
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        public async UniTask Transit(Scenes next, bool reload = false)
        {
            // コモンシーンはアクティブにしない
            if (next == Scenes.Common)
            {
                return;
            }

            Scene current = SceneManager.GetActiveScene();
            if (current.buildIndex == (int)next && !reload)
            {
                return;
            }

            // 実行中の Transit はキャンセル
            _runningCts?.Cancel();
            _runningCts?.Dispose();
            _runningCts = new CancellationTokenSource();

            // ゲート待ちの間に後続の Transit が _runningCts を差し替える（自分の CTS を Cancel・Dispose する）ため、
            // 自分のトークンは待つ前に確保しておく。ゲート取得後に _runningCts を読むと後続のトークンを掴んでしまう
            CancellationToken runningToken = _runningCts.Token;

            await _gate.WaitAsync();
            try
            {
                // ゲート待ちの間に後続の Transit が来ていたら、この遷移は実行しない
                runningToken.ThrowIfCancellationRequested();

                // Destroyされるまたは、キャンセルされたら止まるトークンを作成する
                using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
                    runningToken,
                    this.GetCancellationTokenOnDestroy()
                );
                CancellationToken ct = linked.Token;

                Scene activeScene = SceneManager.GetActiveScene();

                await _transitionPresenter.CoverAsync();
                try
                {
                    if (reload && activeScene.buildIndex == (int)next)
                    {
                        SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex((int)Scenes.Common));
                        await SceneManager.UnloadSceneAsync(activeScene).WithCancellation(ct);
                    }

                    Scene nextScene = await LoadSceneAsync(next, ct);
                    nextScene.BuildLifetimeScopes();

                    // nextScene をメイン(Active)にする
                    SceneManager.SetActiveScene(nextScene);

                    await UnloadOtherScenesAsync(nextScene, ct);
                    await WaitForSceneReadyAsync(nextScene, ct);

                    await _transitionPresenter.RevealAsync();
                }
                catch (OperationCanceledException)
                {
                    await _transitionPresenter.RevealAsync();
                    throw;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    await _transitionPresenter.RevealAsync();
                }
            }
            catch (OperationCanceledException)
            {
                // 連打やDestroyでキャンセルされたのは正常系なので何もしない
            }
            finally
            {
                _gate.Release();
            }
        }

        private static async UniTask<Scene> LoadSceneAsync(Scenes next, CancellationToken ct)
        {
            Scene scene = SceneManager.GetSceneByBuildIndex((int)next);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                await SceneManager.LoadSceneAsync((int)next, LoadSceneMode.Additive).WithCancellation(ct);
                scene = SceneManager.GetSceneByBuildIndex((int)next);
            }
            return scene;
        }

        private static async UniTask UnloadOtherScenesAsync(Scene nextScene, CancellationToken ct)
        {
            // 遷移の連打などで残ったシーンも対象にする。列挙中にはアンロードしない。
            List<Scene> toUnload = new();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.buildIndex != (int)Scenes.Common && scene.buildIndex != nextScene.buildIndex && scene.isLoaded)
                {
                    toUnload.Add(scene);
                }
            }
            foreach (Scene scene in toUnload)
            {
                await SceneManager.UnloadSceneAsync(scene).WithCancellation(ct);
            }
        }

        private static async UniTask WaitForSceneReadyAsync(Scene scene, CancellationToken ct)
        {
            List<UniTask> readyTasks = new();
            foreach (ISceneReady sceneReady in scene.GetComponentsInScene<ISceneReady>())
            {
                readyTasks.Add(WaitReadySafelyAsync(sceneReady, ct));
            }
            if (readyTasks.Count > 0)
            {
                await UniTask.WhenAll(readyTasks);
            }
        }

        // ReadyAsync 内の例外で暗幕が残り続けないよう、キャンセル以外は握りつぶしてフェードインを継続する。
        // キャンセルは正常系（連打・Destroy）なので呼び出し元の catch に委ねるため再送出する。
        private static async UniTask WaitReadySafelyAsync(ISceneReady sceneReady, CancellationToken ct)
        {
            try
            {
                await sceneReady.ReadyAsync(ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnDestroy()
        {
            _runningCts?.Cancel();
            _runningCts?.Dispose();
        }
    }
}
