using MrGro.Core;
using System.Windows;

namespace MrGro.Views.Dialogs
{
    /// <summary>
    /// Interaction logic for CrawlProgressDialog.xaml
    /// </summary>
    public partial class CrawlProgressDialog : Window
    {
        public List<ResourceFile> Result { get; private set; } = new();
        private CancellationTokenSource? cancellationTokenSource = new();

        public CrawlProgressDialog(DependencyCrawler crawler, List<string> inputs, bool ignoreExclude = false)
        {
            InitializeComponent();

            Task.Run(() =>
            {
                try
                {
                    Result = crawler.Crawl(inputs, cancellationTokenSource.Token, ignoreExclude);
                }
                catch (Exception)
                {
                    Finished(false);
                    return;
                }
                Finished(true);
            });
        }

        private void Finished(bool success)
        {
            cancellationTokenSource?.Dispose();
            cancellationTokenSource = null;
            Dispatcher.Invoke(() => {
                if (DialogResult == null)
                    DialogResult = success;
            });
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            cancellationTokenSource?.Cancel();
            cancellationTokenSource?.Dispose();
        }
    }
}
