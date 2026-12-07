using System.Collections.Generic;
using UnityEngine;

// Routes the existing Transform motor around the supply decks in the ground plane.
internal sealed class SupplyWorkerPath
{
    internal const float Margin = 0.05f;
    internal const float DiagonalScale = 1.41421356f;
    private const float DestinationTolerance = 0.025f;
    private const float RetryDelay = 0.25f;

    // Axis and diagonal support planes bound the circular sweep without reserving square corners.
    internal readonly struct Obstacle
    {
        internal readonly Bounds Bounds;
        internal readonly float Diagonal;

        internal Obstacle(Bounds bounds, float diagonal)
        {
            Bounds = bounds;
            Diagonal = diagonal;
        }

        internal bool SameAs(Obstacle other) => Bounds == other.Bounds && Mathf.Approximately(Diagonal, other.Diagonal);

        internal bool Contains(Vector3 point)
        {
            Vector3 local = point - Bounds.center;
            Vector3 half = Bounds.extents;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z &&
                Mathf.Abs(local.x) + Mathf.Abs(local.z) <= Diagonal;
        }

        internal bool Intersects(Vector3 start, Vector3 end)
        {
            Vector3 local = start - Bounds.center;
            Vector3 delta = end - start;
            Vector3 half = Bounds.extents;
            float enter = 0f;
            float exit = 1f;
            return Clip(local.x, delta.x, half.x, ref enter, ref exit) &&
                Clip(local.z, delta.z, half.z, ref enter, ref exit) &&
                Clip(local.x + local.z, delta.x + delta.z, Diagonal, ref enter, ref exit) &&
                Clip(local.x - local.z, delta.x - delta.z, Diagonal, ref enter, ref exit);
        }

        private static bool Clip(float start, float delta, float extent, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 0.000001f) return Mathf.Abs(start) <= extent;
            float a = (-extent - start) / delta;
            float b = (extent - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }
    }

    private struct RouteNode
    {
        internal Vector3 Position;
        internal float Distance;
        internal int Previous;
        internal bool Visited;
    }

    private readonly List<Obstacle> areas = new List<Obstacle>(2);
    private readonly List<RouteNode> nodes = new List<RouteNode>(18);
    private readonly List<Vector3> route = new List<Vector3>(6);
    private Vector3 goal;
    private Vector3 failedStart;
    private int waypointIndex;
    private float retryAt;
    private bool escaping;

    internal void SetAreas(List<Obstacle> current)
    {
        if (areas.Count == current.Count)
        {
            int index = 0;
            while (index < areas.Count && areas[index].SameAs(current[index])) index++;
            if (index == areas.Count) return;
        }
        areas.Clear();
        areas.AddRange(current);
        retryAt = 0f;
    }

    internal void ClearRoute()
    {
        route.Clear();
        retryAt = 0f;
    }

    internal bool CanStandAt(Vector3 position)
    {
        foreach (Obstacle area in areas)
            if (area.Contains(position)) return false;
        return true;
    }

    internal bool TryGetWaypoint(Vector3 start, Vector3 destination, out Vector3 waypoint)
    {
        start.y = destination.y = 0f;
        waypoint = destination;
        if (!CanStandAt(destination)) return false;

        if ((destination - goal).sqrMagnitude <= DestinationTolerance * DestinationTolerance)
        {
            if (route.Count != 0)
            {
                while (waypointIndex < route.Count - 1 && start == route[waypointIndex]) waypointIndex++;
                // Keep the chosen sequence. A small shift of the final goal is safe only if
                // the final leg still clears the obstacles.
                Vector3 next = waypointIndex == route.Count - 1 && !escaping ? destination : route[waypointIndex];
                if ((!escaping || !CanStandAt(start)) && CanTravel(start, next, escaping))
                {
                    waypoint = next;
                    return true;
                }
            }
            else if (Time.time < retryAt && start == failedStart) return false;
        }

        ClearRoute();
        goal = destination;
        waypointIndex = 0;
        escaping = !CanStandAt(start);
        // An unlock or editor move can put the worker inside a newly reserved area.
        if (escaping && TryGetClearPoint(start, out waypoint))
        {
            route.Add(waypoint);
            return true;
        }

        if (!escaping && TryFindRoute(start, destination))
        {
            waypoint = route[0];
            return true;
        }

        failedStart = start;
        retryAt = Time.time + RetryDelay;
        return false;
    }

    private bool TryFindRoute(Vector3 start, Vector3 destination)
    {
        if (!CanStandAt(start) || !CanStandAt(destination)) return false;
        if (CanTravel(start, destination))
        {
            route.Add(destination);
            return true;
        }

        // Find the shortest visible chain around the few convex supply footprints.
        nodes.Clear();
        nodes.Add(new RouteNode { Position = start, Previous = -1 });
        AddNode(destination);
        foreach (Obstacle area in areas) AddCorners(area);

        for (int currentIndex = 0; currentIndex >= 0; currentIndex = FindNearestUnvisited())
        {
            RouteNode current = nodes[currentIndex];
            if (currentIndex == 1)
            {
                for (int index = currentIndex; index != 0; index = nodes[index].Previous)
                    route.Add(nodes[index].Position);
                route.Reverse();
                return true;
            }

            current.Visited = true;
            nodes[currentIndex] = current;
            for (int i = 1; i < nodes.Count; i++)
            {
                RouteNode candidate = nodes[i];
                if (candidate.Visited) continue;
                float distance = current.Distance + Vector3.Distance(current.Position, candidate.Position);
                if (distance >= candidate.Distance || !CanTravel(current.Position, candidate.Position)) continue;
                candidate.Distance = distance;
                candidate.Previous = currentIndex;
                nodes[i] = candidate;
            }
        }
        return false;
    }

    private void AddCorners(Obstacle area)
    {
        Vector3 center = area.Bounds.center;
        float x = area.Bounds.extents.x + Margin;
        float z = area.Bounds.extents.z + Margin;
        float diagonal = area.Diagonal + Margin * DiagonalScale;
        float cornerX = Mathf.Clamp(diagonal - z, 0f, x);
        float cornerZ = Mathf.Clamp(diagonal - x, 0f, z);
        for (int sideX = -1; sideX <= 1; sideX += 2)
        for (int sideZ = -1; sideZ <= 1; sideZ += 2)
        {
            AddCorner(center + new Vector3(sideX * x, 0f, sideZ * cornerZ));
            AddCorner(center + new Vector3(sideX * cornerX, 0f, sideZ * z));
        }
    }

    private void AddCorner(Vector3 position)
    {
        if (CanStandAt(position)) AddNode(position);
    }

    private void AddNode(Vector3 position)
        => nodes.Add(new RouteNode { Position = position, Distance = float.PositiveInfinity });

    private int FindNearestUnvisited()
    {
        int nearest = -1;
        float distance = float.PositiveInfinity;
        for (int i = 1; i < nodes.Count; i++)
        {
            if (nodes[i].Visited || nodes[i].Distance >= distance) continue;
            nearest = i;
            distance = nodes[i].Distance;
        }
        return nearest;
    }

    private bool CanTravel(Vector3 start, Vector3 end, bool leavingOverlap = false)
    {
        foreach (Obstacle area in areas)
        {
            if (leavingOverlap && area.Contains(start)) continue;
            if (area.Intersects(start, end)) return false;
        }
        return true;
    }

    internal bool TryGetClearPoint(Vector3 start, out Vector3 waypoint, Bounds? limit = null)
    {
        start.y = 0f;
        Vector3 nearest = start;
        float distance = float.PositiveInfinity;
        foreach (Obstacle area in areas)
        {
            if (!area.Contains(start)) continue;
            Bounds box = area.Bounds;
            Consider(new Vector3(box.min.x - Margin, 0f, start.z));
            Consider(new Vector3(box.max.x + Margin, 0f, start.z));
            Consider(new Vector3(start.x, 0f, box.min.z - Margin));
            Consider(new Vector3(start.x, 0f, box.max.z + Margin));
        }
        waypoint = nearest;
        return distance < float.PositiveInfinity;

        void Consider(Vector3 candidate)
        {
            float length = (candidate - start).sqrMagnitude;
            if (length >= distance || limit.HasValue && !limit.Value.Contains(candidate) ||
                !CanStandAt(candidate) || !CanTravel(start, candidate, true)) return;
            nearest = candidate;
            distance = length;
        }
    }
}
