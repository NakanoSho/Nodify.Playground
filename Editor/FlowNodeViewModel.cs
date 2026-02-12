using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace Nodify.Playground
{
    public class FlowNodeViewModel : NodeViewModel
    {
        private string? _title;
        public string? Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string? _description;
        public string? Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        public NodifyObservableCollection<ConnectorViewModel> Top { get; } = new NodifyObservableCollection<ConnectorViewModel>();
        public NodifyObservableCollection<ConnectorViewModel> Bottom { get; } = new NodifyObservableCollection<ConnectorViewModel>();
        public NodifyObservableCollection<ConnectorViewModel> Left { get; } = new NodifyObservableCollection<ConnectorViewModel>();
        public NodifyObservableCollection<ConnectorViewModel> Right { get; } = new NodifyObservableCollection<ConnectorViewModel>();

        public IEnumerable<ConnectorViewModel> AllConnectors => Top.Concat(Bottom).Concat(Left).Concat(Right);

        public FlowNodeViewModel()
        {
            Orientation = Orientation.Horizontal;

            Wire(Top, ConnectorSide.Top);
            Wire(Bottom, ConnectorSide.Bottom);
            Wire(Left, ConnectorSide.Left);
            Wire(Right, ConnectorSide.Right);
        }

        private void Wire(NodifyObservableCollection<ConnectorViewModel> list, ConnectorSide side)
        {
            list.WhenAdded(c =>
            {
                c.Node = this;
                c.Side = side;
            })
            .WhenRemoved(c => c.Disconnect());
        }

        public void Disconnect()
        {
            Top.Clear();
            Bottom.Clear();
            Left.Clear();
            Right.Clear();
        }

        public ConnectorViewModel? FirstAvailableConnector()
            => AllConnectors.FirstOrDefault(c => c.AllowsNewConnections());

        public IReadOnlyList<ConnectorViewModel> AvailableConnectors()
            => AllConnectors.Where(c => c.AllowsNewConnections()).ToList();
    }
}
