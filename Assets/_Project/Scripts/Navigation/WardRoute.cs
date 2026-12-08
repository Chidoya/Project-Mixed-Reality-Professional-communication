using UnityEngine;

namespace ProCommVR.Navigation
{
    /// <summary>
    /// The route on the ward plan from the player to the current target, over the route graph of
    /// <see cref="WardNavigationData"/>. When the target changes, Dijkstra runs once from the target node (every node then
    /// knows its distance to the target and the next node on the way). While the player walks, only the best first node
    /// is looked up (a loop over the nodes of the player's area); the route points are rebuilt only when that node
    /// changes. All buffers are made once, in the constructor: nothing is allocated afterwards.
    /// </summary>
    public sealed class WardRoute
    {
        private readonly WardNavigationData _data;
        private readonly int[] _adjacencyStart;
        private readonly int[] _adjacency;
        private readonly float[] _cost;
        private readonly float[] _distance;
        private readonly int[] _next;
        private readonly bool[] _done;
        private readonly Vector2[] _points;
        private int _count;
        private int _targetNode = -1;

        public WardRoute(WardNavigationData data)
        {
            _data = data;
            var nodes = data.Nodes.Length;
            var degree = new int[nodes];
            foreach (var edge in data.Edges)
            {
                if (Valid(edge.A) && Valid(edge.B))
                {
                    degree[edge.A]++;
                    degree[edge.B]++;
                }
            }
            _adjacencyStart = new int[nodes + 1];
            for (var i = 0; i < nodes; i++)
                _adjacencyStart[i + 1] = _adjacencyStart[i] + degree[i];
            _adjacency = new int[_adjacencyStart[nodes]];
            _cost = new float[_adjacency.Length];
            var fill = new int[nodes];
            foreach (var edge in data.Edges)
            {
                if (!Valid(edge.A) || !Valid(edge.B))
                    continue;
                var length = Vector2.Distance(data.Nodes[edge.A].Plan, data.Nodes[edge.B].Plan);
                Add(edge.A, edge.B, length, fill);
                Add(edge.B, edge.A, length, fill);
            }
            _distance = new float[nodes];
            _next = new int[nodes];
            _done = new bool[nodes];
            _points = new Vector2[nodes + 2];
        }

        /// <summary>Number of route points (the player's position first, the target last).</summary>
        public int Count => _count;

        /// <summary>A route point (plan metres).</summary>
        public Vector2 Point(int index) => _points[index];

        /// <summary>The node the route goes to first (-1: none).</summary>
        public int StartNode { get; private set; } = -1;

        /// <summary>The route length from a node to the target (metres; infinity when it cannot be reached).</summary>
        public float DistanceToTarget(int node) => _distance[node];

        /// <summary>Dijkstra from the target node (once per target).</summary>
        public void SetTarget(int targetNode)
        {
            _targetNode = Valid(targetNode) ? targetNode : -1;
            var nodes = _distance.Length;
            for (var i = 0; i < nodes; i++)
            {
                _distance[i] = float.PositiveInfinity;
                _next[i] = -1;
                _done[i] = false;
            }
            StartNode = -1;
            _count = 0;
            if (_targetNode < 0)
                return;
            _distance[_targetNode] = 0f;
            for (var step = 0; step < nodes; step++)
            {
                var current = -1;
                var best = float.PositiveInfinity;
                for (var i = 0; i < nodes; i++)
                {
                    if (!_done[i] && _distance[i] < best)
                    {
                        best = _distance[i];
                        current = i;
                    }
                }
                if (current < 0)
                    break;
                _done[current] = true;
                for (var k = _adjacencyStart[current]; k < _adjacencyStart[current + 1]; k++)
                {
                    var neighbour = _adjacency[k];
                    var distance = best + _cost[k];
                    if (distance < _distance[neighbour])
                    {
                        _distance[neighbour] = distance;
                        _next[neighbour] = current; // from the neighbour, the way to the target goes through current
                    }
                }
            }
        }

        /// <summary>
        /// The best first node for a player at a plan point: in the player's area (walkable area index, -1: anywhere), the
        /// node with the shortest straight line to it (not through the reception desk or a lift) plus its route to the target.
        /// </summary>
        public int BestStart(Vector2 player, int area)
        {
            if (_targetNode < 0)
                return -1;
            var best = BestStartIn(player, area, true);
            if (best < 0)
                best = BestStartIn(player, area, false);
            if (best < 0 && area >= 0)
                best = BestStartIn(player, -1, false);
            return best;
        }

        private int BestStartIn(Vector2 player, int area, bool clearLine)
        {
            var best = -1;
            var bestCost = float.PositiveInfinity;
            var nodes = _data.Nodes;
            for (var i = 0; i < nodes.Length; i++)
            {
                if (float.IsPositiveInfinity(_distance[i]) || (area >= 0 && !_data.InArea(area, nodes[i].Plan)))
                    continue;
                if (clearLine && !_data.LineClear(player, nodes[i].Plan))
                    continue;
                var cost = Vector2.Distance(player, nodes[i].Plan) + _distance[i];
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>The route points: the player, the start node, the next nodes, the target.</summary>
        public void Build(Vector2 player, int start)
        {
            StartNode = start;
            _count = 0;
            if (_targetNode < 0)
                return;
            _points[_count++] = player;
            if (!Valid(start) || float.IsPositiveInfinity(_distance[start]))
            {
                _points[_count++] = _data.Nodes[_targetNode].Plan;
                return;
            }
            for (var node = start; node >= 0 && _count < _points.Length; node = _next[node])
                _points[_count++] = _data.Nodes[node].Plan;
        }

        /// <summary>Moves the first point (the player) without rebuilding the route.</summary>
        public void MovePlayer(Vector2 player)
        {
            if (_count > 0)
                _points[0] = player;
        }

        private bool Valid(int node) => node >= 0 && node < _data.Nodes.Length;

        private void Add(int from, int to, float length, int[] fill)
        {
            var index = _adjacencyStart[from] + fill[from]++;
            _adjacency[index] = to;
            _cost[index] = length;
        }
    }
}
