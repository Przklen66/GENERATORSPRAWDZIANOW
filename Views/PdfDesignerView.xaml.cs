using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Generator_sprawdzianów.Views
{
    /// <summary>
    /// Logika interakcji dla klasy PdfDesignerView.xaml
    /// </summary>
    public partial class PdfDesignerView : Window
    {
        public PdfDesignerView()
        {
            InitializeComponent();
        }

        // ------------------------------
        //  DRAG & DROP DLA LISTBOXA
        // ------------------------------

        private Point _dragStartPoint;
        private int _draggedIndex = -1;
        private AdornerLayer _adornerLayer;
        private DragAdorner _dragAdorner;

        public class DragAdorner : Adorner
        {
            private readonly VisualBrush _brush;
            private double _left;
            private double _top;

            public DragAdorner(UIElement adornedElement, UIElement adornElement)
                : base(adornedElement)
            {
                _brush = new VisualBrush(adornElement)
                {
                    Opacity = 0.6
                };
                IsHitTestVisible = false;
            }

            public void SetPosition(double left, double top)
            {
                _left = left;
                _top = top;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext dc)
            {
                dc.DrawRectangle(_brush, null, new Rect(_left, _top, ActualWidth, ActualHeight));
            }

            protected override Size MeasureOverride(Size constraint)
            {
                return new Size(ActualWidth, ActualHeight);
            }
        }


        private void ListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);

            var listBox = sender as ListBox;
            var item = FindAncestor<ListBoxItem>((DependencyObject)e.OriginalSource);

            if (item != null)
                _draggedIndex = listBox.ItemContainerGenerator.IndexFromContainer(item);
        }

        private int GetCurrentIndex(ListBox listBox, Point point)
        {
            for (int i = 0; i < listBox.Items.Count; i++)
            {
                var item = (ListBoxItem)listBox.ItemContainerGenerator.ContainerFromIndex(i);
                if (item == null)
                    continue;

                var bounds = VisualTreeHelper.GetDescendantBounds(item);
                var topLeft = item.TranslatePoint(new Point(0, 0), listBox);

                if (point.Y < topLeft.Y + bounds.Height / 2)
                    return i;
            }

            return listBox.Items.Count - 1;
        }


        private void ListBox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            var pos = e.GetPosition(null);
            var diff = _dragStartPoint - pos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                var listBox = sender as ListBox;
                var item = FindAncestor<ListBoxItem>((DependencyObject)e.OriginalSource);

                if (item == null)
                    return;

                var element = listBox.ItemContainerGenerator.ItemFromContainer(item);
            


                // tworzymy ghost preview
                if (_dragAdorner == null)
                {
                    _adornerLayer = AdornerLayer.GetAdornerLayer(listBox);
                    if (_adornerLayer != null)
                    {
                        _dragAdorner = new DragAdorner(listBox, item);
                        _adornerLayer.Add(_dragAdorner);
                    }
                }

                // aktualizujemy pozycję ghosta
                if (_dragAdorner != null)
                {
                    var posInListBox = e.GetPosition(listBox);
                    _dragAdorner.SetPosition(posInListBox.X + 5, posInListBox.Y + 5);
                }

                // uruchamiamy drag & drop
                DragDrop.DoDragDrop(item, element, DragDropEffects.Move);

                // po zakończeniu usuwamy ghosta
                if (_dragAdorner != null)
                {
                    _adornerLayer.Remove(_dragAdorner);
                    _dragAdorner = null;
                }

            }
            }
        private void ListBox_Drop(object sender, DragEventArgs e)
        {
            var vm = DataContext as PdfDesignerViewModel;
            if (vm == null)
                return;

            var listBox = (ListBox)sender;

            if (_draggedIndex < 0)
                return;

            // obliczamy indeks docelowy
            int newIndex = GetCurrentIndex(listBox, e.GetPosition(listBox));

            if (newIndex < 0)
                newIndex = vm.Project.PdfSettings.Elements.Count - 1;

            if (newIndex != _draggedIndex)
            {
                vm.Project.PdfSettings.Elements.Move(_draggedIndex, newIndex);
                vm.SelectedElement = vm.Project.PdfSettings.Elements[newIndex];
            }

            _draggedIndex = -1;
        }



        private T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T typed)
                    return typed;

                // Run, FlowDocument itd. nie są Visual – nie wolno ich dawać do VisualTreeHelper
                if (current is Visual || current is Visual3D)
                {
                    current = VisualTreeHelper.GetParent(current);
                }
                else
                {
                    current = LogicalTreeHelper.GetParent(current);
                }
            }

            return null;
        }


        private PdfElement GetItemAt(ListBox listBox, Point point)
        {
            var element = listBox.InputHitTest(point) as DependencyObject;
            var item = FindAncestor<ListBoxItem>(element);

            return item != null
                ? (PdfElement)listBox.ItemContainerGenerator.ItemFromContainer(item)
                : null;
        }
    }
}
