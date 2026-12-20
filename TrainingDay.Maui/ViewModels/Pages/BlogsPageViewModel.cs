using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows.Input;
using TrainingDay.Maui.Models.Database;
using TrainingDay.Maui.Resources.Strings;
using TrainingDay.Maui.Services;
using TrainingDay.Maui.Views;

namespace TrainingDay.Maui.ViewModels.Pages;

public class BlogsPageViewModel : BaseViewModel
{
    private AsyncRelayCommand<BlogViewModel> openBlogCommand;
    private readonly IDataService dataService;

	public BlogsPageViewModel(IDataService dataService)
    {
        this.dataService = dataService;
		BlogsCollection = new ObservableCollection<BlogViewModel>();
    }

    public async void LoadItems()
    {
        if (IsBusy)
        {
            return;
        }

        if (BlogsCollection.Count != 0)
        {
            BlogsCollection.Clear();
        }

        IsBusy = true;

        var dbBlogs = App.Database.GetBlogItems()
            .OrderByDescending(item => item.Published)
            .Select(item => new BlogViewModel(item))
            .ToList();

        var lastDate = dbBlogs.Count == 0? DateTime.MinValue : dbBlogs.FirstOrDefault()!.DateTime;
        try
        {
            var newBlogs = await dataService.GetBlogsAsync(lastDate + TimeSpan.FromSeconds(1));

            if (newBlogs != null)
            {
                foreach (var item in newBlogs)
                {
                    var newBlog = new BlogEntity()
                    {
                        ServerId = item.Id,
                        Content = item.Content,
                        Published = item.Published,
                        Title = item.Title,
                    };
                    var id = App.Database.SaveItem(newBlog);
                    newBlog.Id = id;

                    dbBlogs.Add(new BlogViewModel(newBlog));
                }
            }
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }

        BlogsCollection = new ObservableCollection<BlogViewModel>(dbBlogs.OrderByDescending(item => item.DateTime));
        OnPropertyChanged(nameof(BlogsCollection));

        IsBusy = false;
    }

    private async Task OpenBlog(BlogViewModel sender)
    {
        if (sender is null)
        {
            return;
        }

        try
        {
            var blog = await dataService.GetBlogAsync(sender.ServerId);
            var context = sender;
            if (blog is not null)
            {
                var update = new BlogEntity()
                {
                    ServerId = sender.ServerId,
                    Id = sender.Id,
                    Content = blog.Content,
                    Published = blog.Published,
                    Title = blog.Title,
                };
                App.Database.SaveItem(update, sender.Id);
                context = new BlogViewModel(update);
            }
            else if (sender.IsNew)
            {
                // The request failed and there is no cached content to show instead.
                await Toast.Make(AppResources.BlogLoadFailedString).Show();
                return;
            }

            Dictionary<string, object> param = new Dictionary<string, object> { { "Context", context } };
            await Shell.Current.GoToAsync(nameof(BlogItemPage), param);
        }
        catch (Exception ex)
        {
            LoggingService.TrackError(ex);
        }
    }

    #region Properties

    public ObservableCollection<BlogViewModel> BlogsCollection { get; set; }

    public ICommand OpenBlogCommand => openBlogCommand ?? (openBlogCommand = new AsyncRelayCommand<BlogViewModel>(OpenBlog));

    #endregion
}