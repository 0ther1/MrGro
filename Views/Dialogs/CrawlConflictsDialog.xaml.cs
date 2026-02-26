using MrGro.Core;
using MrGro.Resources;
using MrGro.ViewModels;
using System.Windows;

namespace MrGro.Views.Dialogs
{
    /// <summary>
    /// Interaction logic for CrawlConflictsDialog.xaml
    /// </summary>
    public partial class CrawlConflictsDialog : Window
    {
        CrawlConflictsViewModel viewModel;

        public CrawlConflictsDialog(List<ResourceFile> conflictFiles)
        {
            InitializeComponent();

            viewModel = new (conflictFiles);

            DataContext = viewModel;
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            foreach (var rf in viewModel.Files)
            {
                if (rf.SelectedIndex == -1)
                {
                    MessageBox.Show(
                        this,
                        string.Format(Strings.CrawlConflictsDialog_EmptySourceError, rf.Path),
                        Strings.Common_Error,
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    return;
                }
            }

            foreach (var rf in viewModel.Files)
            {
                int index = rf.SelectedIndex;
                if (rf.ResourceFile.DiskPath != null)
                {
                    if (index == 0)
                    {
                        rf.ResourceFile.PossibleGroEntries = null;
                        continue;
                    }
                    index--;
                }

                rf.ResourceFile.GroEntry = rf.ResourceFile.PossibleGroEntries![index];
                rf.ResourceFile.PossibleGroEntries = null;
            }

            DialogResult = true;
        }
    }
}
