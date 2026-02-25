namespace PNMeshView.Models;

public class OrientedBoundingBoxResult
{
    public double WidthMm, HeightMm, DepthMm;
    public double[] Center = new double[3]; // length = 3, tâm của Bounding Box
    public double[,] Rotation = new double[3, 3]; // 3x3
}
