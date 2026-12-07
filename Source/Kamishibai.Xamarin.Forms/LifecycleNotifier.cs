using System;
using System.Linq;
using Xamarin.Forms;

namespace Kamishibai.Xamarin.Forms
{
    public class LifecycleNotifier<TTarget, TParam> : ILifecycleNotifier<TParam> where TTarget : class 
    {
        private readonly Action<TTarget, TParam> _action;

        private static bool IsTopDown => !(typeof(TTarget) == typeof(IPageUnloadedAware)
                                           || typeof(TTarget) == typeof(IPageClosedAware)
                                           || typeof(TTarget) == typeof(IApplicationOnSleepAware));

        public LifecycleNotifier(Action<TTarget, TParam> action)
        {
            _action = action;
        }

        public void Notify(Page? page, TParam param = default(TParam))
        {
            if (page is null)
            {
                return;
            }

            if (IsTopDown)
            {
                NotifyToPage(page, param);
                NotifyToViewModel(GetViewModel(page), param);
                
                Visit(page, param);
            }
            else
            {
                NotifyBottomUp(page, param);
            }
        }

        internal void NotifyBottomUp(Page page, TParam param, TTarget? viewModel = null, bool useProvidedViewModel = false)
        {
            Visit(page, param);
            NotifyToViewModel(useProvidedViewModel ? viewModel : GetViewModel(page), param);
            NotifyToPage(page, param);
        }

        private void NotifyToPage(Page page, TParam param)
        {
            var pageAsT = page as TTarget;
            if (pageAsT != null)
            {
                _action(pageAsT, param);
            }
        }

        private static TTarget? GetViewModel(Page page)
        {
            var bindingContext = page.BindingContext;
            return page.GetParentPage()?.BindingContext != bindingContext ? bindingContext as TTarget : null;
        }

        private void NotifyToViewModel(TTarget? viewModel, TParam param)
        {
            if (viewModel != null)
            {
                _action(viewModel, param);
            }
        }

        public void Visit(Page page, TParam param)
        {
            if (page is NavigationPage navigationPage)
            {
                Visit(navigationPage, param);
            }
            else if (page is MasterDetailPage masterDetailPage)
            {
                Visit(masterDetailPage, param);
            }
            else if (page is TabbedPage tabbedPage)
            {
                Visit(tabbedPage, param);
            }
            else if (page is CarouselPage carouselPage)
            {
                Visit(carouselPage, param);
            }
        }

        private void Visit(NavigationPage page, TParam param)
        {
            if (typeof(TTarget) == typeof(IPageLoadedAware)
                || typeof(TTarget) == typeof(IPageUnloadedAware))
            {
                Notify(page.CurrentPage, param);
            }
            else if (typeof(TTarget) == typeof(IPageClosedAware)
                || typeof(TTarget) == typeof(IApplicationOnSleepAware))
            {
                foreach (var child in page.Navigation.NavigationStack.Reverse())
                {
                    Notify(child, param);
                }
            }
            else
            {
                foreach (var child in page.Navigation.NavigationStack)
                {
                    Notify(child, param);
                }
            }
        }

        private void Visit(MasterDetailPage page, TParam param)
        {
            if (IsTopDown)
            {
                Notify(page.Master, param);
                Notify(page.Detail, param);
            }
            else
            {
                Notify(page.Detail, param);
                Notify(page.Master, param);
            }
        }

        private void Visit(TabbedPage page, TParam param)
        {
            if (typeof(TTarget) == typeof(IPageLoadedAware)
                || typeof(TTarget) == typeof(IPageUnloadedAware))
            {
                Notify(page.CurrentPage, param);
            }
            else if (typeof(TTarget) == typeof(IPageClosedAware)
                     || typeof(TTarget) == typeof(IApplicationOnSleepAware))
            {
                foreach (var pageChild in page.Children.Reverse())
                {
                    Notify(pageChild, param);
                }
            }
            else
            {
                foreach (var pageChild in page.Children)
                {
                    Notify(pageChild, param);
                }
            }
        }

        private void Visit(CarouselPage page, TParam param)
        {
            if (typeof(TTarget) == typeof(IPageLoadedAware)
                || typeof(TTarget) == typeof(IPageUnloadedAware))
            {
                Notify(page.CurrentPage, param);
            }
            else if (typeof(TTarget) == typeof(IPageClosedAware)
                     || typeof(TTarget) == typeof(IApplicationOnSleepAware))
            {
                foreach (var pageChild in page.Children.Reverse())
                {
                    Notify(pageChild, param);
                }
            }
            else
            {
                foreach (var pageChild in page.Children)
                {
                    Notify(pageChild, param);
                }
            }
        }
    }
}
