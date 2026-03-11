namespace WhereIsBackyardBuilder
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(PhotoPage), typeof(PhotoPage));
        }
    }
}
