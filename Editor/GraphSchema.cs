using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Nodify.Playground
{
    public class GraphSchema
    {
        #region Add Connection

        public bool CanAddConnection(ConnectorViewModel source, object target)
        {
            if (target is ConnectorViewModel con)
            {
                return source != con
                    && source.Node != con.Node
                    && source.Node.Graph == con.Node.Graph
                    && source.AllowsNewConnections()
                    && con.AllowsNewConnections()
                    && !source.IsConnectedTo(con);
            }
            else if (source.AllowsNewConnections() && target is FlowNodeViewModel node)
            {
                return node.AvailableConnectors().Count > 0;
            }

            return false;
        }

        public bool TryAddConnection(ConnectorViewModel source, object? target)
        {
            if (target != null && CanAddConnection(source, target))
            {
                if (target is ConnectorViewModel connector)
                {
                    AddConnection(source, connector);
                    return true;
                }
                else if (target is FlowNodeViewModel node)
                {
                    AddConnection(source, node);
                    return true;
                }
            }

            return false;
        }

        private static (ConnectorViewModel Output, ConnectorViewModel Input) OrderEndpoints(ConnectorViewModel a, ConnectorViewModel b)
        {
            // Undirected edge: keep ordering deterministic.
            return string.CompareOrdinal(a.Id, b.Id) <= 0 ? (a, b) : (b, a);
        }

        private void AddConnection(ConnectorViewModel a, ConnectorViewModel b)
        {
            var (output, input) = OrderEndpoints(a, b);

            a.Node.Graph.Connections.Add(new ConnectionViewModel
            {
                Input = input,
                Output = output
            });
        }

        private void AddConnection(ConnectorViewModel source, FlowNodeViewModel target)
        {
            // For now: first available connector. Next phase can select the closest connector based on mouse position.
            var connector = target.FirstAvailableConnector();
            if (connector != null)
            {
                AddConnection(source, connector);
            }
        }

        #endregion

        public void DisconnectConnector(ConnectorViewModel connector)
        {
            var graph = connector.Node.Graph;
            var connections = connector.Connections.ToList();
            connections.ForEach(c => graph.Connections.Remove(c));
        }

        public void SplitConnection(ConnectionViewModel connection, Point location)
        {
            // Split creates a knot with one connector.
            var knot = new KnotNodeViewModel(connection.Output.Node.Orientation)
            {
                Location = location,
                Flow = ConnectorFlow.Output,
                Connector = new ConnectorViewModel
                {
                    MaxConnections = connection.Output.MaxConnections + connection.Input.MaxConnections,
                    Shape = connection.Input.Shape,
                    Side = connection.Output.Side
                }
            };
            connection.Graph.Nodes.Add(knot);

            AddConnection(connection.Output, knot.Connector);
            AddConnection(knot.Connector, connection.Input);

            connection.Remove();
        }

        public void AddCommentAroundNodes(IList<NodeViewModel> nodes, string? text = default)
        {
            var rect = nodes.GetBoundingBox(50);
            var comment = new CommentNodeViewModel
            {
                Location = rect.Location,
                Size = rect.Size,
                Title = text ?? "New comment"
            };

            nodes[0].Graph.Nodes.Add(comment);
        }

        /// <summary>
        /// Rewires all connections from the source connector to the target connector if possible.
        /// </summary>
        public void Rewire(ConnectorViewModel source, ConnectorViewModel target)
        {
            if (source == target)
            {
                return;
            }

            var connectionsToRewire = source.Connections.ToList();
            foreach (var connection in connectionsToRewire)
            {
                var other = connection.Input == source ? connection.Output : connection.Input;

                if (CanAddConnection(other, target))
                {
                    source.Node.Graph.Connections.Remove(connection);
                    AddConnection(other, target);
                }
            }
        }
    }
}
