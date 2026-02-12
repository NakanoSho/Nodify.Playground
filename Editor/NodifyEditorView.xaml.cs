using Nodify.Events;
using Nodify.Interactivity;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Nodify.Playground
{
    public partial class NodifyEditorView : UserControl
    {
        public NodifyEditor EditorInstance => Editor;

        private readonly DispatcherTimer _interactionDebounce;

        public NodifyEditorView()
        {
            InitializeComponent();

            EditorInstance.ActiveNavigationLayerChanged += DisplayActiveNavigationLayer;

            _interactionDebounce = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(180)
            };
            _interactionDebounce.Tick += (_, __) => EndInteraction();

            // Hide existing connection routes while interacting (dragging nodes / panning / zooming)
            EditorInstance.PreviewMouseDown += (_, __) => BeginInteraction();
            EditorInstance.PreviewMouseUp += (_, __) => ScheduleEndInteraction();
            EditorInstance.MouseLeave += (_, __) => EndInteraction();
            EditorInstance.PreviewMouseWheel += (_, __) => BeginInteraction();
            EditorInstance.PreviewMouseMove += Editor_PreviewMouseMove;
        }

        static NodifyEditorView()
        {
            InputProcessor.Shared<Connector>.ReplaceHandlerFactory<ConnectorState.Connecting>(elem => new CustomConnecting(elem));
            InputProcessor.Shared<Connector>.RegisterHandlerFactory(elem => new RetargetConnections(elem));
        }

        private void Editor_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            // If user is holding mouse buttons, assume dragging/panning.
            if (e.LeftButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed)
            {
                BeginInteraction();
            }
        }

        private void BeginInteraction()
        {
            if (EditorSettings.Instance.HideConnectionsDuringInteraction && EditorInstance.DataContext is NodifyEditorViewModel vm)
            {
                vm.SuppressConnections = true;
            }

            _interactionDebounce.Stop();
        }

        private void ScheduleEndInteraction()
        {
            if (!EditorSettings.Instance.HideConnectionsDuringInteraction)
            {
                EndInteraction();
                return;
            }

            _interactionDebounce.Stop();
            _interactionDebounce.Start();
        }

        private void EndInteraction()
        {
            _interactionDebounce.Stop();

            if (EditorInstance.DataContext is NodifyEditorViewModel vm)
            {
                vm.SuppressConnections = false;
            }
        }

        private void Minimap_Zoom(object sender, ZoomEventArgs e)
        {
            BeginInteraction();
            EditorInstance.ZoomAtPosition(e.Zoom, e.Location);
            ScheduleEndInteraction();
        }

        private void DisplayActiveNavigationLayer(KeyboardNavigationLayerId layerId)
        {
            var editorVm = (NodifyEditorViewModel)EditorInstance.DataContext;

            if (layerId == KeyboardNavigationLayerId.Nodes)
            {
                editorVm.KeyboardNavigationLayer = nameof(KeyboardNavigationLayerId.Nodes);
            }
            else if (layerId == KeyboardNavigationLayerId.Connections)
            {
                editorVm.KeyboardNavigationLayer = nameof(KeyboardNavigationLayerId.Connections);
            }
            else if (layerId == KeyboardNavigationLayerId.Decorators)
            {
                editorVm.KeyboardNavigationLayer = nameof(KeyboardNavigationLayerId.Decorators);
            }
            else
            {
                editorVm.KeyboardNavigationLayer = "Custom";
            }
        }
    }
}
