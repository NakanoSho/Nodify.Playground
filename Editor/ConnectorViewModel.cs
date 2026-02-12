using System;
using System.Linq;
using System.Windows;

namespace Nodify.Playground
{
    // Kept for backward compatibility with Nodify's playground patterns.
    // This project treats connections as undirected (no IN/OUT constraint).
    public enum ConnectorFlow
    {
        Input,
        Output
    }

    public enum ConnectorSide
    {
        Top,
        Bottom,
        Left,
        Right
    }

    public enum ConnectorShape
    {
        Circle,
        Triangle,
        Square,
    }

    public class ConnectorViewModel : ObservableObject
    {
        /// <summary>
        /// Stable connector id used to keep undirected edge endpoint ordering deterministic.
        /// </summary>
        public string Id { get; } = Guid.NewGuid().ToString("N");

        private string? _title;
        public string? Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private ConnectorSide _side;
        public ConnectorSide Side
        {
            get => _side;
            set => SetProperty(ref _side, value);
        }

        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            set => SetProperty(ref _isConnected, value);
        }

        private Point _anchor;
        public Point Anchor
        {
            get => _anchor;
            set => SetProperty(ref _anchor, value);
        }

        private NodeViewModel _node = default!;
        public NodeViewModel Node
        {
            get => _node;
            internal set
            {
                if (SetProperty(ref _node, value))
                {
                    OnNodeChanged();
                }
            }
        }

        private ConnectorShape _shape;
        public ConnectorShape Shape
        {
            get => _shape;
            set => SetProperty(ref _shape, value);
        }

        // Deprecated: used only by older playground behaviors.
        public ConnectorFlow Flow { get; private set; } = ConnectorFlow.Output;

        public int MaxConnections { get; set; } = 2;

        public NodifyObservableCollection<ConnectionViewModel> Connections { get; } = new NodifyObservableCollection<ConnectionViewModel>();

        public ConnectorViewModel()
        {
            Connections.WhenAdded(c =>
            {
                c.Input.IsConnected = true;
                c.Output.IsConnected = true;
            }).WhenRemoved(c =>
            {
                if (c.Input.Connections.Count == 0)
                {
                    c.Input.IsConnected = false;
                }

                if (c.Output.Connections.Count == 0)
                {
                    c.Output.IsConnected = false;
                }
            });
        }

        protected virtual void OnNodeChanged()
        {
            // Preserve old behavior for knots; otherwise undirected.
            if (Node is KnotNodeViewModel knot)
            {
                Flow = knot.Flow;
            }
            else
            {
                Flow = ConnectorFlow.Output;
            }
        }

        public bool IsConnectedTo(ConnectorViewModel con)
            => Connections.Any(c => c.Input == con || c.Output == con);

        public virtual bool AllowsNewConnections()
            => Connections.Count < MaxConnections;

        public void Disconnect()
            => Node.Graph.Schema.DisconnectConnector(this);
    }
}
