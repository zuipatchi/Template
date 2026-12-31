using Common.Option;
using Common.SceneManagement;
using Common.SoundManagement;
using Common.Store;
using Common.Transition;
using Common.UI;
using VContainer;
using VContainer.Unity;

namespace Common.Injector
{
    public class CommonLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<ModalStore>(Lifetime.Singleton).AsSelf();
            builder.Register<OptionExitRouter>(Lifetime.Singleton).AsSelf();
            builder.RegisterComponentInHierarchy<OptionPresenter>().AsSelf();
            builder.RegisterEntryPoint<OptionModel>(Lifetime.Singleton).AsSelf();
            builder.RegisterComponentInHierarchy<SoundPlayer>().AsSelf();
            builder.RegisterEntryPoint<SoundStore>(Lifetime.Singleton).AsSelf();
            builder.RegisterEntryPoint<SceneBgmPlayer>(Lifetime.Singleton);
            builder.Register<UiSoundPlayer>(Lifetime.Singleton).AsSelf();
            builder.RegisterComponentInHierarchy<TransitionPresenter>().AsSelf();
            builder.RegisterComponentInHierarchy<SceneTransitioner>().AsSelf();
            builder.Register(resolver =>
            {
                OptionPresenter presenter = resolver.Resolve<OptionPresenter>();
                UiHitTester tester = presenter.GetComponent<UiHitTester>();
                return tester != null ? tester : presenter.gameObject.AddComponent<UiHitTester>();
            }, Lifetime.Singleton);
        }
    }
}
