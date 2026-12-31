using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace Common.Transition
{
    public class TransitionPresenter : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.4f;

        private VisualElement _overlay;
        private Tweener _currentTween;

        private void Awake()
        {
            UIDocument uiDocument = GetComponent<UIDocument>();
            // 見た目は Transition.uss の .transition-overlay に定義
            _overlay = uiDocument.rootVisualElement.Q<VisualElement>("TransitionOverlay");
            if (_overlay == null)
            {
                Debug.LogError("TransitionOverlay が見つかりませんでした。UIDocument に Transition.uxml が割り当てられているか確認してください。");
            }
        }

        private void OnDestroy()
        {
            _currentTween?.Kill();
            _currentTween = null;
        }

        public async UniTask CoverAsync(float? duration = null, bool unscaled = false)
        {
            await AnimateAsync(from: 0f, to: 1f, Ease.InQuad, hideOnComplete: false, duration, unscaled);
        }

        public async UniTask RevealAsync(float? duration = null, bool unscaled = false)
        {
            await AnimateAsync(from: 1f, to: 0f, Ease.OutQuad, hideOnComplete: true, duration, unscaled);
        }

        private async UniTask AnimateAsync(float from, float to, Ease ease, bool hideOnComplete, float? duration, bool unscaled)
        {
            float seconds = duration ?? _duration;
            if (!float.IsFinite(seconds) || seconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }
            float opacity = from;
            _overlay.style.opacity = opacity;
            _overlay.style.display = DisplayStyle.Flex;
            // 暗幕が出ている間はクリックを受け止め、下のシーン UI やオプションを操作させない
            // （遷移中に別の遷移が始まり、暗幕が残ったまま操作不能になるのを防ぐ）
            _overlay.pickingMode = PickingMode.Position;

            _currentTween?.Kill();
            UniTaskCompletionSource tcs = new();
            Tweener tween = null;
            tween = DOTween.To(
                () => opacity,
                v =>
                {
                    opacity = v;
                    _overlay.style.opacity = v;
                },
                to,
                seconds
            )
            .SetUpdate(unscaled)
            .SetEase(ease)
            .OnComplete(() =>
            {
                // 完了通知の継続から次の演出や破棄が同期的に始まることがある。
                if (_currentTween == tween)
                {
                    _currentTween = null;
                }
                if (hideOnComplete)
                {
                    _overlay.style.display = DisplayStyle.None;
                    _overlay.pickingMode = PickingMode.Ignore;
                }
                tcs.TrySetResult();
            })
            .OnKill(() =>
            {
                if (_currentTween == tween)
                {
                    _currentTween = null;
                }
                tcs.TrySetResult();
            });
            _currentTween = tween;

            await tcs.Task;
        }
    }
}
