using System.Collections.ObjectModel;
using System.Linq;
using FakeItEasy;
using Kamishibai.Xamarin.Forms.Tests.Mocks;
using Xamarin.Forms;
using Xunit;

namespace Kamishibai.Xamarin.Forms.Tests
{
    public class MultiPageBehaviorFixture
    {
        public MultiPageBehaviorFixture()
        {
            // Initializes Xamarin.Forms services.
            var platformServicesFake = FakeItEasy.A.Fake<global::Xamarin.Forms.Internals.IPlatformServices>();
            Device.PlatformServices = platformServicesFake;
        }

        [Fact]
        public void OnCurrentPageChanged()
        {
            var eventRecoder = new EventRecorder();
            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            var contentPageMock2 = new ContentPageMock(eventRecoder) { Title = "contentPageMock2" };
            var tabbedPageMock = new TabbedPageMock(eventRecoder);
            tabbedPageMock.Children.Add(contentPageMock1);
            tabbedPageMock.Children.Add(contentPageMock2);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());

            tabbedPageMock.CurrentPage = contentPageMock2;

            Assert.Equal(2, eventRecoder.Count);

            Assert.NotNull(eventRecoder[0]);
            Assert.Equal(contentPageMock2, eventRecoder[0].Sender);
            Assert.Equal("OnLoaded", eventRecoder[0].CallerMemberName);
            Assert.Null(eventRecoder[0].Parameter);

            Assert.NotNull(eventRecoder[1]);
            Assert.Equal(contentPageMock1, eventRecoder[1].Sender);
            Assert.Equal("OnUnloaded", eventRecoder[1].CallerMemberName);
            Assert.Null(eventRecoder[1].Parameter);
        }

        [Fact]
        public void OnCurrentPageChanged_ToNull()
        {
            var eventRecoder = new EventRecorder();
            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            var tabbedPageMock = new TabbedPageMock(eventRecoder);
            tabbedPageMock.Children.Add(contentPageMock1);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());

            tabbedPageMock.Children.Clear();

            Assert.Equal(2, eventRecoder.Count);

            Assert.NotNull(eventRecoder[0]);
            Assert.Equal(contentPageMock1, eventRecoder[0].Sender);
            Assert.Equal("OnClosed", eventRecoder[0].CallerMemberName);
            Assert.Null(eventRecoder[0].Parameter);
        }

        [Fact]
        public void OnCurrentPageChanged_ToNotNull()
        {
            var eventRecoder = new EventRecorder();
            var tabbedPageMock = new TabbedPageMock(eventRecoder);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());

            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            tabbedPageMock.Children.Add(contentPageMock1);

            Assert.Equal(2, eventRecoder.Count);

            Assert.NotNull(eventRecoder[0]);
            Assert.Equal(contentPageMock1, eventRecoder[0].Sender);
            Assert.Equal("OnInitialize", eventRecoder[0].CallerMemberName);
            Assert.Null(eventRecoder[0].Parameter);

            Assert.NotNull(eventRecoder[1]);
            Assert.Equal(contentPageMock1, eventRecoder[1].Sender);
            Assert.Equal("OnLoaded", eventRecoder[1].CallerMemberName);
            Assert.Null(eventRecoder[1].Parameter);
        }

        [Fact]
        public void OnPagesChanged_WhenAddChild()
        {
            var eventRecoder = new EventRecorder();
            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            var tabbedPageMock = new TabbedPageMock(eventRecoder);
            tabbedPageMock.Children.Add(contentPageMock1);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());

            var contentPageMock2 = new ContentPageMock(eventRecoder) { Title = "contentPageMock2" };
            tabbedPageMock.Children.Add(contentPageMock2);

            Assert.Equal(1, eventRecoder.Count);

            Assert.NotNull(eventRecoder[0]);
            Assert.Equal(contentPageMock2, eventRecoder[0].Sender);
            Assert.Equal("OnInitialize", eventRecoder[0].CallerMemberName);
            Assert.Null(eventRecoder[0].Parameter);
        }

        [Fact]
        public void OnPagesChanged_WhenRemoveChild()
        {
            var eventRecoder = new EventRecorder();
            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            var contentPageMock2 = new ContentPageMock(eventRecoder) { Title = "contentPageMock2" };
            var tabbedPageMock = new TabbedPageMock(eventRecoder);
            tabbedPageMock.Children.Add(contentPageMock1);
            tabbedPageMock.Children.Add(contentPageMock2);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());

            tabbedPageMock.Children.Remove(contentPageMock1);

            Assert.Equal(3, eventRecoder.Count);

            Assert.NotNull(eventRecoder[0]);
            Assert.Equal(contentPageMock1, eventRecoder[0].Sender);
            Assert.Equal("OnClosed", eventRecoder[0].CallerMemberName);
            Assert.Null(eventRecoder[0].Parameter);

            Assert.NotNull(eventRecoder[1]);
            Assert.Equal(contentPageMock2, eventRecoder[1].Sender);
            Assert.Equal("OnLoaded", eventRecoder[1].CallerMemberName);
            Assert.Null(eventRecoder[1].Parameter);

            Assert.NotNull(eventRecoder[2]);
            Assert.Equal(contentPageMock1, eventRecoder[2].Sender);
            Assert.Equal("OnUnloaded", eventRecoder[2].CallerMemberName);
            Assert.Null(eventRecoder[2].Parameter);
        }

        [Fact]
        public void MovingAnItemsSourceTabDoesNotInitializeOrCloseIt()
        {
            var recorder = new EventRecorder();
            var items = new ObservableCollection<string> { "first", "second" };
            var tabs = new TabbedPage
            {
                ItemTemplate = new DataTemplate(() => new ContentPageMock(recorder)),
                ItemsSource = items
            };
            var first = tabs.Children[0];
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            items.Move(0, 1);

            Assert.Same(first, tabs.Children[1]);
            Assert.DoesNotContain(recorder, e => e.CallerMemberName == nameof(IPageInitializeAware.OnInitialize)
                || e.CallerMemberName == nameof(IPageClosedAware.OnClosed));
        }

        [Fact]
        public void ClearingItemsSourceClosesEveryRemovedTab()
        {
            var recorder = new EventRecorder();
            var items = new ObservableCollection<string> { "first", "second" };
            var tabs = new TabbedPage
            {
                ItemTemplate = new DataTemplate(() => new ContentPageMock(recorder)),
                ItemsSource = items
            };
            var previous = tabs.Children.ToArray();
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            items.Clear();

            Assert.Empty(tabs.Children);
            Assert.Equal(previous, recorder.Where(e => e.CallerMemberName == nameof(IPageClosedAware.OnClosed))
                .Select(e => e.Sender));
        }

        [Fact]
        public void ReplacingItemsSourceInitializesNewTabBeforeItLoads()
        {
            var recorder = new EventRecorder();
            var tabs = new TabbedPage
            {
                ItemTemplate = new DataTemplate(() => new ContentPageMock(recorder)),
                ItemsSource = new ObservableCollection<ViewModelMock> { new ViewModelMock(recorder) }
            };
            var old = tabs.Children[0];
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            var viewModel = new ViewModelMock(recorder);
            tabs.ItemsSource = new ObservableCollection<ViewModelMock> { viewModel };

            var current = Assert.Single(tabs.Children);
            Assert.NotSame(old, current);
            Assert.Equal(new[] { nameof(IPageInitializeAware.OnInitialize), nameof(IPageLoadedAware.OnLoaded) },
                recorder.Where(e => ReferenceEquals(e.Sender, current)).Select(e => e.CallerMemberName));
            Assert.Equal(new[] { nameof(IPageInitializeAware.OnInitialize), nameof(IPageLoadedAware.OnLoaded) },
                recorder.Where(e => ReferenceEquals(e.Sender, viewModel)).Select(e => e.CallerMemberName));
            Assert.Equal(new[] { nameof(IPageUnloadedAware.OnUnloaded), nameof(IPageClosedAware.OnClosed) },
                recorder.Where(e => ReferenceEquals(e.Sender, old)).Select(e => e.CallerMemberName));
        }

        [Fact]
        public void ClearingItemsSourceClosesTheRemovedTabViewModel()
        {
            var recorder = new EventRecorder();
            var item = new ViewModelMock(recorder);
            var items = new ObservableCollection<ViewModelMock> { item };
            var tabs = new TabbedPage
            {
                ItemTemplate = new DataTemplate(() => new ContentPageMock(recorder)),
                ItemsSource = items
            };
            var page = tabs.Children[0];
            Assert.Same(item, page.BindingContext);
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            items.Clear();

            Assert.Null(page.BindingContext);
            Assert.Equal(new object[] { item, page }, recorder.Where(e => e.CallerMemberName == nameof(IPageClosedAware.OnClosed))
                .Select(e => e.Sender));
        }

        [Fact]
        public void ClearingItemsSourceDoesNotCloseTheContainerViewModel()
        {
            var recorder = new EventRecorder();
            var shared = new ViewModelMock(recorder);
            var items = new ObservableCollection<ViewModelMock> { shared };
            var tabs = new TabbedPage
            {
                BindingContext = shared,
                ItemTemplate = new DataTemplate(() => new ContentPageMock(recorder)),
                ItemsSource = items
            };
            var page = tabs.Children[0];
            Assert.Same(shared, page.BindingContext);
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            items.Clear();

            Assert.Same(shared, tabs.BindingContext);
            Assert.DoesNotContain(recorder, e => ReferenceEquals(e.Sender, shared)
                && e.CallerMemberName == nameof(IPageClosedAware.OnClosed));
        }

        [Fact]
        public void AddingAnItemsSourceTabKeepsParameterizedInitialization()
        {
            var viewModel = A.Fake<IPageInitializeAware<object>>();
            var items = new ObservableCollection<IPageInitializeAware<object>>();
            var tabs = new TabbedPage
            {
                ItemTemplate = new DataTemplate(() => new ContentPage()),
                ItemsSource = items
            };
            tabs.Behaviors.Add(new MultiPageBehavior<Page>());

            items.Add(viewModel);

            A.CallTo(() => viewModel.OnInitialize(null)).MustHaveHappenedOnceExactly();
        }

        [Fact]
        public void OnDetachingFrom()
        {
            var eventRecoder = new EventRecorder();
            var contentPageMock1 = new ContentPageMock(eventRecoder) { Title = "contentPageMock1" };
            var contentPageMock2 = new ContentPageMock(eventRecoder) { Title = "contentPageMock2" };
            var tabbedPageMock = new TabbedPageMock(eventRecoder);
            tabbedPageMock.Children.Add(contentPageMock1);
            tabbedPageMock.Children.Add(contentPageMock2);

            tabbedPageMock.Behaviors.Add(new MultiPageBehavior<Page>());
            tabbedPageMock.Behaviors.Clear();

            tabbedPageMock.CurrentPage = contentPageMock2;

            Assert.Equal(0, eventRecoder.Count);
        }

    }
}
