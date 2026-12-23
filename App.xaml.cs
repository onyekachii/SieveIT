using SeiveIT.Services.Interface;

namespace SeiveIT
{
    public partial class App : Application
    {
        public static IServiceManager serviceManager;
        public App(IServiceManager sm)
        {
            InitializeComponent();
            UserAppTheme = AppTheme.Light;
            serviceManager = sm;
            MainPage = new AppShell();
        }
    }
}
