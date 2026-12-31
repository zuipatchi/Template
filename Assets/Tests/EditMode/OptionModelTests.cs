using Common.Option;
using NUnit.Framework;
using R3;
using UnityEngine;

namespace Tests.EditMode
{
    public class OptionModelTests
    {
        private OptionModel _model;
        private bool _hadBgm;
        private bool _hadSe;
        private float _bgm;
        private float _se;

        [SetUp]
        public void SetUp()
        {
            _hadBgm = PlayerPrefs.HasKey("bgmVolume");
            _hadSe = PlayerPrefs.HasKey("seVolume");
            _bgm = PlayerPrefs.GetFloat("bgmVolume");
            _se = PlayerPrefs.GetFloat("seVolume");
            PlayerPrefs.DeleteKey("bgmVolume");
            PlayerPrefs.DeleteKey("seVolume");
            _model = new OptionModel();
        }

        [TearDown]
        public void TearDown()
        {
            RestoreVolume("bgmVolume", _hadBgm, _bgm);
            RestoreVolume("seVolume", _hadSe, _se);
            PlayerPrefs.Save();
        }

        private static void RestoreVolume(string key, bool existed, float value)
        {
            if (existed)
            {
                PlayerPrefs.SetFloat(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void オプションの開閉状態を通知する()
        {
            bool received = false;
            using System.IDisposable _ = _model.ModalOpen.Subscribe(value => received = value);
            _model.SetModalOpen(true);
            Assert.IsTrue(received);
            _model.SetModalOpen(false);
            Assert.IsFalse(received);
        }

        [Test]
        public void BGM音量が0未満の場合は0にクランプされる()
        {
            _model.SetBGMVolume(-1f);
            Assert.AreEqual(0f, _model.BGMVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void BGM音量が1より大きい場合は1にクランプされる()
        {
            _model.SetBGMVolume(2f);
            Assert.AreEqual(1f, _model.BGMVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void BGM音量が正常範囲の値を設定できる()
        {
            _model.SetBGMVolume(0.7f);
            Assert.AreEqual(0.7f, _model.BGMVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void SE音量が0未満の場合は0にクランプされる()
        {
            _model.SetSEVolume(-0.5f);
            Assert.AreEqual(0f, _model.SEVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void SE音量が1より大きい場合は1にクランプされる()
        {
            _model.SetSEVolume(1.5f);
            Assert.AreEqual(1f, _model.SEVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void BGM音量変更でReactivePropertyが通知する()
        {
            float received = -1f;
            using System.IDisposable _ = _model.BGMVolume.Subscribe(v => received = v);

            _model.SetBGMVolume(0.3f);

            Assert.AreEqual(0.3f, received, 0.001f);
        }

        [Test]
        public void BGM音量未保存の場合はデフォルト値0_5が復元される()
        {
            _model.Start();
            Assert.AreEqual(0.5f, _model.BGMVolume.CurrentValue, 0.001f);
        }

        [Test]
        public void PlayerPrefsに保存したBGM音量が起動時に復元される()
        {
            _model.SetBGMVolume(0.8f);

            OptionModel newModel = new();
            newModel.Start();

            Assert.AreEqual(0.8f, newModel.BGMVolume.CurrentValue, 0.001f);
        }
    }
}
