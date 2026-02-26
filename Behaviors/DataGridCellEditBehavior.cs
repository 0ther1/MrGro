using Microsoft.Xaml.Behaviors;
using System.Windows.Controls;
using System.Windows.Input;

namespace MrGro.Behaviors
{
    /// <summary>
    /// Behavior for editing DataGrid cells on F2 key
    /// </summary>
    public class DataGridCellEditBehavior : Behavior<DataGrid>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.PreviewKeyDown += OnPreviewKeyDown;
        }

        protected override void OnDetaching()
        {
            AssociatedObject.PreviewKeyDown -= OnPreviewKeyDown;
            base.OnDetaching();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
            {
                var dataGrid = (DataGrid)sender;

                if (!dataGrid.IsReadOnly)
                {
                    dataGrid.BeginEdit();
                    e.Handled = true;
                }
            }
        }
    }
}
