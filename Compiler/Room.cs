using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BobMapper.Model.MapObjects;
using NetTopologySuite.Geometries;
using NetTopologySuite.Operation.Polygonize;
using NetTopologySuite.Triangulate.Polygon;

namespace BobMapper.Compiler
{
    internal class Room
    {
        internal int Id { get; set; }
        internal Polygon Area { get; set; }
        
        internal Room(int id, Polygon area)
        {
            Id = id;
            Area = area;
        }

        internal static List<Room> GenerateRooms(List<Wall> walls, List<Door> doors, bool autoOutside)
        {
            //Using dependency cause im lazy afffffffffffffff
            List<Room> rooms = new List<Room>();
            var polygonizer = new Polygonizer();
            foreach (Wall wall in walls)
            {
                NetTopologySuite.Geometries.Coordinate point1 = new(wall.Point1.SnappedXPos, wall.Point1.SnappedYPos);
                NetTopologySuite.Geometries.Coordinate point2 = new(wall.Point2.SnappedXPos, wall.Point2.SnappedYPos);
                LineString lineString = new LineString(new[] { point1, point2 });
                polygonizer.Add(lineString);
            }
            foreach (Door door in doors)
            {
                NetTopologySuite.Geometries.Coordinate point1 = new(door.Point1.SnappedXPos, door.Point1.SnappedYPos);
                NetTopologySuite.Geometries.Coordinate point2 = new(door.Point2.SnappedXPos, door.Point2.SnappedYPos);
                LineString lineString = new LineString(new[] { point1, point2 });
                polygonizer.Add(lineString);
            }
            var polygons = polygonizer.GetPolygons().Cast<Polygon>().ToList();
            if(polygons.Count == 0)
            {
                return rooms;
            }
            int autoOutsideModifier = autoOutside ? 0 : 1;
            //Must have been absolutely hammered when I wrote this loop
            for (int i = 2 + autoOutsideModifier; i <= polygons.Count + 1 + autoOutsideModifier; i++)
            {
                Room room = new Room(i, polygons[i - 2 - autoOutsideModifier]);
                rooms.Add(room);
            }
            return rooms;
        }
        
        //All this triangle bullshit has given me way too many headaches
        //This is why there is such abysmal ai slop here. I am ashamed of myself
        //One day I will rewrite this and repent my sins against god.
        internal static List<List<Triangle>> GenerateTriangles(List<Room> rooms, int width, int height)
        {
            
            GeometryFactory factory = new();
            int minX = -width / 2;
            int minY = -height / 2;
            Geometry outside = factory.ToGeometry(new Envelope(minX, minX + width, minY, minY + height));
            foreach (Room room in rooms)
            {
                outside = outside.Difference(room.Area);
            }
            List<List<Triangle>> groups = new();
            groups.Add(GenerateAreaTriangles(outside));
            groups.Add(new List<Triangle>());

            foreach (Room room in rooms)
            {
                while (groups.Count <= room.Id)
                    groups.Add(new List<Triangle>());
                groups[room.Id] = GenerateAreaTriangles(room.Area);
            }
            return groups;
        }

        internal static List<Triangle> GenerateAreaTriangles(Geometry area)
        {
            List<Triangle> triangles = new();
            if (area.IsEmpty)
                return triangles;
            Envelope bounds = area.EnvelopeInternal;
            GeometryFactory factory = area.Factory;
            bool AddTriangle(NetTopologySuite.Geometries.Coordinate a, 
                NetTopologySuite.Geometries.Coordinate b, 
                NetTopologySuite.Geometries.Coordinate c)
            {
                Polygon polygon = factory.CreatePolygon(
                    new[] { a, b, c, a }
                );
                if (!area.Covers(polygon))
                    return false;
                triangles.Add(new Triangle(a, b, c));
                return true;
            }
            for (int y = (int)Math.Floor(bounds.MinY);
                 y < (int)Math.Ceiling(bounds.MaxY); y++)
            {
                for (int x = (int)Math.Floor(bounds.MinX);
                     x < (int)Math.Ceiling(bounds.MaxX); x++)
                {
                    NetTopologySuite.Geometries.Coordinate a = new(x, y);
                    NetTopologySuite.Geometries.Coordinate b = new(x + 1, y);
                    NetTopologySuite.Geometries.Coordinate c = new(x + 1, y + 1);
                    NetTopologySuite.Geometries.Coordinate d = new(x, y + 1);

                    bool first = AddTriangle(a, c, d);
                    bool second = AddTriangle(a, b, c);

                    if (!first && !second)
                    {
                        AddTriangle(a, b, d);
                        AddTriangle(d, b, c);
                    }
                }
            }

            return triangles;
        }

        internal static List<byte> TrianglesAsBytes( List<Room> rooms, int width, int height)
        {
            List<byte> triangleBytes = new();
            var groups = GenerateTriangles(rooms, width, height);
            triangleBytes.AddRange(BitConverter.GetBytes(groups.Count));
            foreach (var triangles in groups)
            {
                triangleBytes.AddRange(BitConverter.GetBytes(triangles.Count));

                foreach (Triangle triangle in triangles)
                {
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P0.X));
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P0.Y));
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P1.X));
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P1.Y));
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P2.X));
                    triangleBytes.AddRange(BitConverter.GetBytes((float)triangle.P2.Y));
                }
            }

            return triangleBytes;
        }

        internal static int GetPointRoomId(float x, float y, List<Room> rooms, bool autoOutside)
        {
            //This gets run after we know a point is not on a wall or a door, so a wall check is not needed
            Point point = new(x, y);
            Room room = rooms.FirstOrDefault(x => x.Area.Covers(point));
            if(room == null)
            {
                if (autoOutside)
                {
                    return 1;
                }
                else
                {
                    return 2;
                }
            }
            return room.Id;
        }
    }
}
