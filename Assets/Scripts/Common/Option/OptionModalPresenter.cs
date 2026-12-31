using System;
using R3;
using UnityEngine.UIElements;

namespace Common.Option
{
    public class OptionModalPresenter
    {
        private readonly OptionModel _optionModel;
        private readonly Action _onClose;
        private readonly Action _onExit;
        private readonly Action _onConfirmQuit;
        private readonly Action _onCancelQuit;

        private Button _exitButton;
        private Button _cancelQuitButton;
        private VisualElement _settingsCard;
        private VisualElement _confirmationCard;

        public OptionModalPresenter(OptionModel optionModel, Action onClose, Action onExit, Action onConfirmQuit, Action onCancelQuit)
        {
            _optionModel = optionModel;
            _onClose = onClose;
            _onExit = onExit;
            _onConfirmQuit = onConfirmQuit;
            _onCancelQuit = onCancelQuit;
        }

        public void Setup(TemplateContainer modal, CompositeDisposable disposables)
        {
            _settingsCard = modal.Q("OptionSettingsCard");
            _confirmationCard = modal.Q("QuitConfirmationCard");
            modal.Q<Button>("ConfirmQuitButton").clicked += _onConfirmQuit;
            _cancelQuitButton = modal.Q<Button>("CancelQuitButton");
            _cancelQuitButton.clicked += _onCancelQuit;
            Button closeButton = modal.Q<Button>("CloseButton");
            closeButton.clicked += _onClose;

            _exitButton = modal.Q<Button>("ExitButton");
            _exitButton.clicked += _onExit;

            BindVolumeSlider(modal, "BGMSlider", _optionModel.BGMVolume, _optionModel.SetBGMVolume, disposables);
            BindVolumeSlider(modal, "SESlider", _optionModel.SEVolume, _optionModel.SetSEVolume, disposables);
        }

        public void ShowConfirmation(bool show, bool focus = true)
        {
            _settingsCard.style.display = show ? DisplayStyle.None : DisplayStyle.Flex;
            _confirmationCard.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (focus)
            {
                (show ? _cancelQuitButton : _exitButton).Focus();
            }
        }

        // Model → Slider（表示の同期）と Slider → Model（操作の反映）を双方向に繋ぐ。
        private static void BindVolumeSlider(
            TemplateContainer modal,
            string sliderName,
            ReadOnlyReactiveProperty<float> volume,
            Action<float> setVolume,
            CompositeDisposable disposables)
        {
            Slider slider = modal.Q<Slider>(sliderName);
            slider.value = volume.CurrentValue;
            volume
                .Subscribe(v => slider.SetValueWithoutNotify(v))
                .AddTo(disposables);
            slider.RegisterValueChangedCallback(evt => setVolume(evt.newValue));
        }

        // モーダルは Common で一度だけ生成して使い回すため、開くたびに現在シーンに応じたラベル・表示へ差し替える。
        public void SetExit(string label, bool visible)
        {
            if (_exitButton == null)
            {
                return;
            }
            _exitButton.text = label;
            _exitButton.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
