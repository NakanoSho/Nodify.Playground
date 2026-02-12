using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Nodify.Playground
{
    public struct NodesGeneratorSettings
    {
        private static readonly Random _rand = new Random();

        public NodesGeneratorSettings(uint count)
        {
            GridSnap = 15;
            MinNodesCount = MaxNodesCount = count;

            // Total connectors per node (distributed across sides)
            MinConnectorsCount = 0;
            MaxConnectorsCount = 20;

            MaxConnectorsPerSide = (int)EditorSettings.Instance.MaxAttachPointsPerSide;

            // Compact port-style labels (e.g., GE1, GE2, ...).
            ConnectorNameGenerator = (s, i) => $"GE{i + 1}";
            NodeNameGenerator = (s, i) => $"Node {i}";
            NodeDescriptionGenerator = (s, i) => $"Description {i}";
            NodeLocationGenerator = (s, i) =>
            {
                static double EaseOut(double percent, double increment, double start, double end, double total)
                    => -end * (increment /= total) * (increment - 2) + start;

                var xDistanceBetweenNodes = _rand.Next(150, 350);
                var yDistanceBetweenNodes = _rand.Next(200, 350);
                var randSignX = _rand.Next(0, 100) > 50 ? 1 : -1;
                var randSignY = _rand.Next(0, 100) > 50 ? 1 : -1;
                var gridOffsetX = i * xDistanceBetweenNodes;
                var gridOffsetY = i * yDistanceBetweenNodes;

                var x = gridOffsetX * Math.Sin(xDistanceBetweenNodes * randSignX / (i + 1));
                var y = gridOffsetY * Math.Sin(yDistanceBetweenNodes * randSignY / (i + 1));
                var easeX = x * EaseOut(i / count, i, 1, 0.01, count);
                var easeY = y * EaseOut(i / count, i, 1, 0.01, count);

                x = s.Snap((int)easeX);
                y = s.Snap((int)easeY);

                return new Point(x, y);
            };
        }

        public uint GridSnap;
        public uint MinNodesCount;
        public uint MaxNodesCount;

        public uint MinConnectorsCount;
        public uint MaxConnectorsCount;

        public int MaxConnectorsPerSide;

        public Func<NodesGeneratorSettings, uint, string?> ConnectorNameGenerator;
        public Func<NodesGeneratorSettings, uint, string?> NodeNameGenerator;
        public Func<NodesGeneratorSettings, uint, string?> NodeDescriptionGenerator;
        public Func<NodesGeneratorSettings, uint, Point> NodeLocationGenerator;

        public int Snap(int x)
            => x / (int)GridSnap * (int)GridSnap;
    }

    public static class RandomNodesGenerator
    {
        private static readonly Random _rand = new Random();

        public static List<T> GenerateNodes<T>(NodesGeneratorSettings settings)
            where T : FlowNodeViewModel, new()
        {
            var nodes = new List<T>();
            var count = _rand.Next((int)settings.MinNodesCount, (int)settings.MaxNodesCount + 1);

            for (uint i = 0; i < count; i++)
            {
                var node = new T
                {
                    Title = settings.NodeNameGenerator(settings, i),
                    Description = settings.NodeDescriptionGenerator(settings, i),
                    Location = settings.NodeLocationGenerator(settings, i)
                };

                nodes.Add(node);

                var total = _rand.Next((int)settings.MinConnectorsCount, (int)settings.MaxConnectorsCount + 1);

                // Allow "one side concentrated" cases.
                var concentratedSide = (ConnectorSide)_rand.Next(0, 4);
                var concentratedCount = _rand.Next(0, Math.Min(settings.MaxConnectorsPerSide, total) + 1);

                if (concentratedCount > 0)
                {
                    AddConnectors(node, settings, concentratedSide, concentratedCount);
                }

                var remaining = total - concentratedCount;
                while (remaining > 0)
                {
                    var side = (ConnectorSide)_rand.Next(0, 4);
                    var canAdd = settings.MaxConnectorsPerSide - CountSide(node, side);
                    if (canAdd <= 0)
                    {
                        continue;
                    }

                    var add = Math.Min(remaining, _rand.Next(1, Math.Min(canAdd, 6) + 1));
                    AddConnectors(node, settings, side, add);
                    remaining -= add;
                }
            }

            return nodes;
        }

        private static int CountSide(FlowNodeViewModel node, ConnectorSide side)
            => side switch
            {
                ConnectorSide.Top => node.Top.Count,
                ConnectorSide.Bottom => node.Bottom.Count,
                ConnectorSide.Left => node.Left.Count,
                ConnectorSide.Right => node.Right.Count,
                _ => 0
            };

        private static void AddConnectors(FlowNodeViewModel node, NodesGeneratorSettings settings, ConnectorSide side, int count)
        {
            var list = GenerateConnectors(settings, count);

            switch (side)
            {
                case ConnectorSide.Top:
                    node.Top.AddRange(list);
                    break;
                case ConnectorSide.Bottom:
                    node.Bottom.AddRange(list);
                    break;
                case ConnectorSide.Left:
                    node.Left.AddRange(list);
                    break;
                case ConnectorSide.Right:
                    node.Right.AddRange(list);
                    break;
            }
        }

        public static List<ConnectionViewModel> GenerateConnections(IList<NodeViewModel> nodes)
        {
            HashSet<NodeViewModel> visited = new HashSet<NodeViewModel>(nodes.Count);
            List<ConnectionViewModel> connections = new List<ConnectionViewModel>(nodes.Count);

            for (uint i = 0; i < nodes.Count; i++)
            {
                var n1 = nodes[_rand.Next(0, nodes.Count)];
                var n2 = nodes[_rand.Next(0, nodes.Count)];

                if (n1 == n2 && !(visited.Add(n1) && visited.Add(n2)))
                {
                    continue;
                }

                var a = GetAllConnectors(n1);
                var b = GetAllConnectors(n2);

                connections.AddRange(ConnectPins(a, b));
            }

            return connections;
        }

        private static List<ConnectorViewModel> GetAllConnectors(NodeViewModel node)
            => node switch
            {
                FlowNodeViewModel flow => flow.AllConnectors.ToList(),
                KnotNodeViewModel knot => new List<ConnectorViewModel> { knot.Connector },
                _ => new List<ConnectorViewModel>()
            };

        public static List<ConnectionViewModel> ConnectPins(IList<ConnectorViewModel> a, IList<ConnectorViewModel> b)
        {
            Dictionary<ConnectorViewModel, HashSet<ConnectorViewModel>> connections = new Dictionary<ConnectorViewModel, HashSet<ConnectorViewModel>>();
            List<ConnectionViewModel> result = new List<ConnectionViewModel>();

            if (a.Count == 0 || b.Count == 0)
            {
                return result;
            }

            for (int di = 0; di < b.Count; di++)
            {
                var endB = b[di];

                if (!connections.TryGetValue(endB, out var bConns))
                {
                    bConns = new HashSet<ConnectorViewModel>();
                    connections.Add(endB, bConns);
                }

                var conNum = _rand.Next(0, Math.Min(a.Count, 4) + 1);
                for (int ci = 0; ci < conNum; ci++)
                {
                    var endA = a[_rand.Next(0, a.Count)];

                    if (!connections.TryGetValue(endA, out var aConns))
                    {
                        aConns = new HashSet<ConnectorViewModel>();
                        connections.Add(endA, aConns);
                    }

                    if (endA == endB || aConns.Contains(endB) || bConns.Contains(endA))
                    {
                        continue;
                    }

                    var (output, input) = string.CompareOrdinal(endA.Id, endB.Id) <= 0 ? (endA, endB) : (endB, endA);

                    var connection = new ConnectionViewModel
                    {
                        Input = input,
                        Output = output
                    };
                    result.Add(connection);

                    aConns.Add(endB);
                    bConns.Add(endA);
                }
            }

            return result;
        }

        public static List<ConnectorViewModel> GenerateConnectors(NodesGeneratorSettings settings, int count)
        {
            var list = new List<ConnectorViewModel>(count);

            for (uint i = 0; i < count; i++)
            {
                int shapeVal = _rand.Next() % 3;
                var connector = new ConnectorViewModel
                {
                    Title = settings.ConnectorNameGenerator(settings, i),
                    Shape = PlaygroundSettings.Instance.UseCustomConnectors ? (ConnectorShape)shapeVal : ConnectorShape.Square
                };

                list.Add(connector);
            }

            return list;
        }
    }
}
