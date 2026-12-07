using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Xamarin.Forms;

namespace Kamishibai.Xamarin.Forms
{
    public class MultiPageBehavior<TPage> : BehaviorBase<MultiPage<TPage>> where TPage : Page
    {
        private readonly BehaviorInjector _behaviorInjector = new BehaviorInjector();
        private readonly Dictionary<TPage, IPageClosedAware> _itemViewModels =
            new Dictionary<TPage, IPageClosedAware>();
        private TPage[] _children = Array.Empty<TPage>();

        protected TPage PreviousPage { get; set; }
        protected override void OnAttachedTo(MultiPage<TPage> bindableObject)
        {
            base.OnAttachedTo(bindableObject);
            PreviousPage = AssociatedObject.CurrentPage;
            _children = bindableObject.Children.ToArray();
            foreach (var page in _children)
            {
                TrackItemViewModel(page);
            }
            AssociatedObject.CurrentPageChanged += OnCurrentPageChanged;
            AssociatedObject.PagesChanged += OnPagesChanged;
        }

        protected override void OnDetachingFrom(MultiPage<TPage> bindableObject)
        {
            AssociatedObject.PagesChanged -= OnPagesChanged;
            AssociatedObject.CurrentPageChanged -= OnCurrentPageChanged;
            _children = Array.Empty<TPage>();
            _itemViewModels.Clear();
            base.OnDetachingFrom(bindableObject);
        }

        private void OnCurrentPageChanged(object sender, EventArgs eventArgs)
        {
            // Xamarin.Forms can select a new page before raising PagesChanged on a reset.
            var current = AssociatedObject.CurrentPage;
            if (current != null && !_children.Contains(current) && AssociatedObject.Children.Contains(current))
            {
                return;
            }

            NotifySelectionChanged();
        }

        private void NotifySelectionChanged()
        {
            AssociatedObject.CurrentPage?.OnLoaded();
            PreviousPage?.OnUnloaded();
            PreviousPage = AssociatedObject.CurrentPage;
        }

        private void OnPagesChanged(object sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            var children = AssociatedObject.Children;
            if (_children.SequenceEqual(children))
            {
                return;
            }

            var previous = _children;
            var current = children.ToArray();
            _children = current;

            foreach (var page in current.Except(previous))
            {
                TrackItemViewModel(page);
                if (eventArgs.Action == NotifyCollectionChangedAction.Reset)
                {
                    page.OnInitialize();
                }
                else
                {
                    page.OnInitialize((object)null);
                }
                _behaviorInjector.Inject(page);
            }

            if (PreviousPage != AssociatedObject.CurrentPage)
            {
                NotifySelectionChanged();
            }

            foreach (var page in previous.Except(current))
            {
                _itemViewModels.TryGetValue(page, out var itemViewModel);
                var bindingContext = page.BindingContext;
                var viewModel = bindingContext == null ? itemViewModel : bindingContext as IPageClosedAware;
                _itemViewModels.Remove(page);
                page.OnClosed(ReferenceEquals(viewModel, AssociatedObject.BindingContext) ? null : viewModel);
            }
        }

        private void TrackItemViewModel(TPage page)
        {
            // Xamarin.Forms clears an ItemsSource page's binding context before reporting its removal.
            if (AssociatedObject.ItemsSource != null
                && page.BindingContext is IPageClosedAware viewModel
                && !ReferenceEquals(viewModel, AssociatedObject.BindingContext))
            {
                _itemViewModels[page] = viewModel;
            }
        }
    }
}
