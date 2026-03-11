namespace WhereIsBackyardBuilder;

public partial class PhotoPage : ContentPage
{
    private readonly PhotoPageViewModel _viewModel;

    public PhotoPage(PhotoPageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnShareClicked(object sender, EventArgs e)
    {
        try
        {
            var screenshot = await _overlayGrid.CaptureAsync();
            if (screenshot == null) return;

            var fileName = $"backyard_builder_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            using (var stream = await screenshot.OpenReadAsync())
            using (var fileStream = File.Create(filePath))
            {
                await stream.CopyToAsync(fileStream);
            }

            await Share.RequestAsync(new ShareFileRequest
            {
                Title = "Share photo",
                File = new ShareFile(filePath)
            });
        }
        catch { }
    }
}
