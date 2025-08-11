using System.Windows.Forms;
using System.Drawing;
using System.Numerics;
using System.Linq;
using System.Collections.Generic;
using System;
using System.Media;
using System.Timers;


//A mixture of two previous small-scale testing. This uses the perlin noise algorithm to generate caves,
//Then uses the seededBrownianMotion algorithm to populate the walls with different ores


//Controls:
//WASD controls the viewport in standard FPS style
//Plus/Minus zooms the screen in and out, within a designated range
//V toggles the view mode, from the two combined to just seeing the ores

public class ProgramController
{


    public void initialiseProgram()
    {
        (int width, int height) windowDimensions = (900, 900);

        (int width, int height) worldDimensions = (512, 512);

        //Perlin Noise Variables:
        int noiseIterations = 8;

        double[] octaveWeights = new double[noiseIterations];
        octaveWeights[0] = 1.1;
        octaveWeights[1] = 0.75;
        octaveWeights[2] = 0.095;
        octaveWeights[3] = 0.0625;
        octaveWeights[4] = 0.03;
        octaveWeights[5] = 0.015;
        octaveWeights[6] = 0.0075;
        octaveWeights[7] = 0.00325;

        double frequency = 0.045;

        //Higher means more solid
        double blockThreshold = 0.45;
        double decreasePerY = 0.0001;
        double maximumThreshold = 0.45;//Only decreasing so...
        double minimumThreshold = 0.42;

        int vectorCount = 3;

        //SeededBrownianMotion Variables:
        BlockGenerationVariables[] ores = {
        new BlockGenerationVariables(1, new Block(Color.Black), 8, 360),
        new BlockGenerationVariables(0.1, new Block(Color.Red), 1, 4, (0.3, 0.6, 0.1, 0.0, 0.0, 0.0, 0.0, 0.0)),
        new BlockGenerationVariables(0.4, new Block(Color.Blue), 2, 40)
        };
        int maxAttempts = 15;



        WorldContext worldContext = new WorldContext();

        worldContext.generateWorld(worldDimensions, noiseIterations, octaveWeights, frequency, vectorCount, blockThreshold, decreasePerY, maximumThreshold, minimumThreshold, ores, maxAttempts);

        CustomWindow window = new CustomWindow(worldContext, windowDimensions);

        window.ShowDialog();
    }
}

public class ProgramInitialiser
{
    public static void Main(string[] args)
    {
        ProgramController pc = new ProgramController();
        pc.initialiseProgram();
    }
}

public class CustomWindow : Form
{
    WorldContext worldContext;
    (int width, int height) screenDimensions;
    (int x, int y) screenOffset = (0,0);
    (bool up, bool down, bool left, bool right) keyCodeList = (false, false, false, false);
    double pixelsPerBlock = 6;
    double zoomChange = 0.4;
    double maxZoom = 16;
    double minZoom = 1;

    (int left, int right, int up, int down) movementSpeed = (8, 8, 8, 8);
    int tickSpeed = 20;


    bool viewMode = false;


    public CustomWindow(WorldContext worldContext, (int width, int height) screenDimensions)
    {
        this.worldContext = worldContext;
        Size = new System.Drawing.Size(screenDimensions.width, screenDimensions.height);
        this.screenDimensions = screenDimensions;
        DoubleBuffered = true;

        SizeChanged += updateScreenSize;

        this.KeyDown += onKeyPressed;
        this.KeyUp += onKeyReleased;

        System.Timers.Timer t = new System.Timers.Timer();
        t.Interval = tickSpeed;
        t.Elapsed += onTickTimer;
        t.Start();
    }

    public void updateScreenSize(object sender, EventArgs e)
    {
        screenDimensions.width = this.Size.Width;
        screenDimensions.height = this.Size.Height;

    }

    public void onKeyPressed(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.OemMinus)
        {
            if (pixelsPerBlock > minZoom)
            {
                int screenOffsetInBlocksX = (int)Math.Floor(screenOffset.x / pixelsPerBlock);
                int screenOffsetInBlocksY = (int)Math.Floor(screenOffset.y / pixelsPerBlock);
                (int x, int y) centreBeforeChange = ((int)((screenDimensions.width / pixelsPerBlock) / 2 + screenOffsetInBlocksX), (int)((screenDimensions.height / pixelsPerBlock) / 2 + screenOffsetInBlocksY));
                pixelsPerBlock -= zoomChange;
                (int x, int y) centreAfterChange = ((int)((screenDimensions.width / pixelsPerBlock) / 2), (int)((screenDimensions.height / pixelsPerBlock) / 2));
                int zoomOffsetX = (int)((centreBeforeChange.x - centreAfterChange.x) * pixelsPerBlock);
                int zoomOffsetY = (int)((centreBeforeChange.y - centreAfterChange.y) * pixelsPerBlock);

                screenOffset.x = zoomOffsetX + screenOffset.x - (int)(screenOffsetInBlocksX * (pixelsPerBlock + zoomChange));
                screenOffset.y = zoomOffsetY + screenOffset.y - (int)(screenOffsetInBlocksY * (pixelsPerBlock + zoomChange));

                this.Refresh();
            }
        }
        else if (e.KeyCode == Keys.Oemplus)
        {
            if (pixelsPerBlock < maxZoom)
            {
                int screenOffsetInBlocksX = (int)Math.Floor(screenOffset.x / pixelsPerBlock);
                int screenOffsetInBlocksY = (int)Math.Floor(screenOffset.y / pixelsPerBlock);
                (int x, int y) centreBeforeChange = ((int)((screenDimensions.width / pixelsPerBlock) / 2 + screenOffsetInBlocksX), (int)((screenDimensions.height / pixelsPerBlock) / 2 + screenOffsetInBlocksY));
                pixelsPerBlock += zoomChange;
                (int x, int y) centreAfterChange = ((int)((screenDimensions.width / pixelsPerBlock) / 2), (int)((screenDimensions.height / pixelsPerBlock) / 2));
                int zoomOffsetX = (int)((centreBeforeChange.x - centreAfterChange.x) * pixelsPerBlock);
                int zoomOffsetY = (int)((centreBeforeChange.y - centreAfterChange.y) * pixelsPerBlock);

                screenOffset.x = zoomOffsetX + screenOffset.x - (int)(screenOffsetInBlocksX * (pixelsPerBlock - zoomChange));
                screenOffset.y = zoomOffsetY + screenOffset.y - (int)(screenOffsetInBlocksY * (pixelsPerBlock - zoomChange));

                this.Refresh();
            }
        }
        else if (e.KeyCode == Keys.V)
        {
            viewMode = !viewMode;
            this.Refresh();

        }

        if (e.KeyCode == Keys.D && !keyCodeList.left)
        {
            keyCodeList.left = true;
        }
        if (e.KeyCode == Keys.A && !keyCodeList.right)
        {
            keyCodeList.right = true;
        }
        if (e.KeyCode == Keys.W && !keyCodeList.up)
        {
            keyCodeList.up = true;
        }
        if (e.KeyCode == Keys.S && !keyCodeList.down)
        {
            keyCodeList.down = true;
        }
    }

    public void onKeyReleased(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.D && keyCodeList.left)
        {
                keyCodeList.left = false;
        }
        if (e.KeyCode == Keys.A && keyCodeList.right)
        {
            keyCodeList.right = false;
        }
        if (e.KeyCode == Keys.W && keyCodeList.up)
        {
            keyCodeList.up = false;
        }
        if (e.KeyCode == Keys.S && keyCodeList.down)
        {
            keyCodeList.down = false;
        }
    }

    public void onTickTimer(object sender, ElapsedEventArgs e)
    {
        bool anyPressed = false;
        if (keyCodeList.left)
        {
            screenOffset.x += movementSpeed.left;
            anyPressed = true;
        }
        if (keyCodeList.right)
        {
            screenOffset.x -= movementSpeed.right;
            anyPressed = true;
        }
        if (keyCodeList.up)
        {
            screenOffset.y -= movementSpeed.up;
            anyPressed = true;
        }

        if (keyCodeList.down)
        {
            screenOffset.y += movementSpeed.down;
            anyPressed = true;
        }

        if (anyPressed)
        {
            this.Refresh();
        }

    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;

        int screenOffsetInBlocksX = (int)Math.Floor(screenOffset.x / pixelsPerBlock);
        int screenOffsetInBlocksY = (int)Math.Floor(screenOffset.y / pixelsPerBlock);

        int screenOffsetInPixelsX = -(int)(screenOffset.x - screenOffsetInBlocksX * pixelsPerBlock);
        int screenOffsetInPixelsY = -(int)(screenOffset.y - screenOffsetInBlocksY * pixelsPerBlock);

        Bitmap lowResolution = new Bitmap((int)(screenDimensions.width / pixelsPerBlock) + 2, (int)(screenDimensions.height / pixelsPerBlock) + 2); //Only have a bitmap with the pixels on screen
        for (int x = 0; x < (int)(screenDimensions.width / pixelsPerBlock) + 2; x++)
        {
            for (int y = 0; y < (int)(screenDimensions.height / pixelsPerBlock) + 2; y++)
            {
                if (x + screenOffsetInBlocksX < worldContext.getBlockArray().GetLength(0) && x + screenOffsetInBlocksX >= 0 && y + screenOffsetInBlocksY < worldContext.getBlockArray().GetLength(1) && y + screenOffsetInBlocksY >= 0)
                {
                    if (!viewMode)
                    {
                        Block block = worldContext.getBlockArray()[x + screenOffsetInBlocksX, y + screenOffsetInBlocksY];
                        if (block != null)
                        {
                            lowResolution.SetPixel(x, y, block.color);

                        }
                    }
                    else
                    {
                        Block block = worldContext.getOreArray()[x + screenOffsetInBlocksX, y + screenOffsetInBlocksY];
                        if (block != null)
                        {
                            lowResolution.SetPixel(x, y, block.color);

                        }
                    }
                }
            }
        }

        
        graphics.DrawImage(resizeBitmap(lowResolution, (int)(screenDimensions.width + 2 * pixelsPerBlock), (int)(screenDimensions.height + 2 * pixelsPerBlock)), screenOffsetInPixelsX, screenOffsetInPixelsY);
    }

    public Bitmap resizeBitmap(Bitmap src, int outputWidth, int outputHeight)
    {
        Bitmap result = new Bitmap(outputWidth, outputHeight);
        using (Graphics g = Graphics.FromImage(result))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.DrawImage(src, 0, 0, outputWidth, outputHeight);
        }
        return result;
    }
}

public class WorldContext
{
    double[,] perlinNoiseArray;
    BlockGenerationVariables[,] brownianMotionArray;
    Block[,] blockArray;

    Block[,] oreArray;

    public Block[,] getBlockArray()
    {
        return blockArray;
    }

    public Block[,] getOreArray()
    {
        return oreArray;
    }

    public void generateWorld((int width, int height) worldDimensions, int perlinNoiseIterations, double[] octaveWeights, double frequency, int vectorCount, double blockThreshold, double changePerY, double maximumThreshold, double minimumThreshold, BlockGenerationVariables[] oresArray, int brownianAttemptCount)
    {
        perlinNoiseArray = new double[worldDimensions.width, worldDimensions.height];
        brownianMotionArray = new BlockGenerationVariables[worldDimensions.width, worldDimensions.height];
        blockArray = new Block[worldDimensions.width, worldDimensions.height];
        oreArray = new Block[worldDimensions.width, worldDimensions.height];

        perlinNoise(worldDimensions, perlinNoiseIterations, octaveWeights, frequency, vectorCount);
        seededBrownianMotion(oresArray, brownianAttemptCount);
        combineAlgorithms(blockThreshold, changePerY, maximumThreshold, minimumThreshold);
        generateOreArray(brownianMotionArray);
    }

    public void generateOreArray(BlockGenerationVariables[,] ores) {
        for (int x = 0; x < ores.GetLength(0); x++)
        {
            for (int y = 0; y < ores.GetLength(1); y++)
            {
                if (ores[x, y] != null)
                {
                    oreArray[x, y] = ores[x, y].block;
                }
                else
                {
                    oreArray[x, y] = new Block(Color.White);
                }
            }
        }
    }

    public void perlinNoise((int width, int height) worldDimensions, int perlinNoiseIterations, double[] octaveWeights, double frequency, int vectorCount)
    {
        PerlinNoise pn = new PerlinNoise(worldDimensions, perlinNoiseIterations, vectorCount);
        int[] g = generateRandomIntArray();
        perlinNoiseArray = pn.generatePerlinNoise(g, worldDimensions, octaveWeights, frequency);
    }

    public int[] generateRandomIntArray()
    {
        int[] initialArray = new int[256];
        List<int> sortedArray = new List<int>();

        for (int i = 0; i < initialArray.Count(); i++)
        {
            sortedArray.Add(i);
        }
        for (int i = 0; i < initialArray.Count(); i++)
        {
            Random r = new Random();
            int rIndex = r.Next(0, sortedArray.Count());
            initialArray[i] = sortedArray[rIndex];
            sortedArray.RemoveAt(rIndex);
        }

        int[] outputArray = new int[initialArray.Count() * 2];
        for (int i = 0; i < outputArray.Count(); i++)
        {
            outputArray[i] = initialArray[i % 255];
        }

        return outputArray;
    }
    public void seededBrownianMotion(BlockGenerationVariables[] oresArray, int attemptCount)
    {
        SeededBrownianMotion sbm = new SeededBrownianMotion();
        brownianMotionArray = sbm.seededBrownianMotion(brownianMotionArray, oresArray);
        brownianMotionArray = sbm.brownianAlgorithm(brownianMotionArray, attemptCount);
    }
    public void combineAlgorithms(double blockThreshold, double changePerY, double maximumThreshold, double minimumThreshold)
    {
        for (int x = 0; x < blockArray.GetLength(0); x++)
        {
            for (int y = 0; y < blockArray.GetLength(1); y++)
            {
                if (perlinNoiseArray[x, y] > changeThresholdByDepth(blockThreshold, changePerY, y, maximumThreshold, minimumThreshold))
                { //If it's above the block threshold, set the block to be air, 
                    blockArray[x, y] = new Block(Color.White);
                }
                else if (brownianMotionArray[x, y] != null)
                {
                    blockArray[x, y] = new Block(brownianMotionArray[x, y].block);
                }
                else
                {
                    blockArray[x, y] = new Block(Color.White);
                }
            }
        }
    }

    public double changeThresholdByDepth(double blockThreshold, double changePerY, double y, double maximumThreshold, double minimumThreshold)
    {
        blockThreshold = blockThreshold - changePerY * y;
        if (blockThreshold > maximumThreshold) {
            blockThreshold = maximumThreshold;
        } else if (blockThreshold < minimumThreshold) {
            blockThreshold = minimumThreshold;
        }

        return blockThreshold;
    }


}

public class Block
{
    public Color color;

    public Block(Color color)
    {
        this.color = color;
    }
    public Block(Block b)
    {
        color = b.color;
    }
}

public class BlockGenerationVariables
{
    public double seedDensity;
    public Block block;
    public int maxSingleSpread;
    public int currentSingleSpread;
    public int oreVeinSpread;

    public int identifier;

    public List<BlockGenerationVariables> veinList = new List<BlockGenerationVariables>();

    public (double north, double northEast, double east, double southEast, double south, double southWest, double west, double northWest) directionWeights = (0.125, 0.125, 0.125, 0.125, 0.125, 0.125, 0.125, 0.125); //Perfectly weighted as default
    public BlockGenerationVariables(double seedDensity, Block block, int maxSingleSpread, int oreVeinSpread, (double north, double northEast, double east, double southEast, double south, double southWest, double west, double northWest) directionWeights)
    {
        this.seedDensity = seedDensity;
        this.block = block;
        this.maxSingleSpread = maxSingleSpread;
        this.currentSingleSpread = maxSingleSpread;
        this.oreVeinSpread = oreVeinSpread;
        this.directionWeights = directionWeights;
        
    }

    public BlockGenerationVariables(double seedDensity, Block block, int maxSingleSpread, int oreVeinSpread)
    {
        this.seedDensity = seedDensity;
        this.block = block;
        this.maxSingleSpread = maxSingleSpread;
        this.currentSingleSpread = maxSingleSpread;
        this.oreVeinSpread = oreVeinSpread;
    }

    public BlockGenerationVariables(BlockGenerationVariables blockVariables)
    {
        seedDensity = blockVariables.seedDensity;
        block = blockVariables.block;
        maxSingleSpread = blockVariables.maxSingleSpread;
        currentSingleSpread = blockVariables.maxSingleSpread;
        oreVeinSpread = blockVariables.oreVeinSpread;
        directionWeights = blockVariables.directionWeights;
        veinList = blockVariables.veinList;
        identifier = blockVariables.identifier + 2;
    }

    public void hasSpread()
    {
        currentSingleSpread -= 1;
        oreVeinSpread -= 1;
    }

    public void hasSpreadVein(int oreVeinSpread)
    {
        this.oreVeinSpread = oreVeinSpread;
    }

    public void initialiseVeinList(BlockGenerationVariables thisBlock)
    {
        veinList = new List<BlockGenerationVariables>();
        veinList.Add(thisBlock);
     }

    public void updateVeinList(BlockGenerationVariables newBlock)
    {
        if (!veinList.Contains(newBlock))
        {
            veinList.Add(newBlock);
        }
    }

}

public class PerlinNoise
{
    List<double[,]> pixelOctaves = new List<double[,]>();

    Vector2[] randomisedUnitVectors;
    public PerlinNoise((int outputSizeX, int outputSizeY) outputDimensions, int octaveCount, int vectorCount)
    {
        randomisedUnitVectors = new Vector2[vectorCount];
        for (int octaves = 0; octaves < octaveCount; octaves++)
        {
            pixelOctaves.Add(new double[outputDimensions.outputSizeX, outputDimensions.outputSizeY]);
        }
    }

    public void randomiseVectorArray(int[] g)
    {
        double radiansPerIndex = 2 * Math.PI / randomisedUnitVectors.Count();

        for (int i = 0; i < randomisedUnitVectors.Count(); i++)
        {
            randomisedUnitVectors[i] = Vector2.Create((float)Math.Cos(radiansPerIndex * g[i]), (float)Math.Sin(radiansPerIndex * g[i]));
        }
    }


    public double[,] generatePerlinNoise(int[] g, (int noiseOutputSizeX, int noiseOutputSizeY) outputDimensions, double[] octaveWeights, double frequency)
    {
        double[,] noiseOutput = new double[outputDimensions.noiseOutputSizeX, outputDimensions.noiseOutputSizeY];

        randomiseVectorArray(g);

        for (int i = 0; i < pixelOctaves.Count(); i++)
        {
            //pixelOctaves[i] = randomlyInitialisePixelArray(pixelOctaves[i]);
            pixelOctaves[i] = perlinAlgorithm(pixelOctaves[i], frequency * Math.Pow(2, i), g);
            noiseOutput = addNoiseToOutput(noiseOutput, pixelOctaves[i], octaveWeights[i]);
        }


        return noiseOutput;
    }

    public double[,] addNoiseToOutput(double[,] currentNoise, double[,] newNoise, double octaveWeight)
    {
        double[,] cumulatedNoise = new double[currentNoise.GetLength(0), currentNoise.GetLength(1)];

        for (int x = 0; x < currentNoise.GetLength(0); x++)
        {
            for (int y = 0; y < currentNoise.GetLength(1); y++)
            {
                double cumulateNoise = currentNoise[x, y] + octaveWeight * newNoise[x, y];
                double boundedNoise = cumulateNoise / (1 + octaveWeight);
                cumulatedNoise[x, y] = boundedNoise;

            }
        }

        return cumulatedNoise;
    }
    public double[,] perlinAlgorithm(double[,] pixels, double frequency, int[] g)
    {
        for (int x = 0; x < pixels.GetLength(0); x++)
        {
            for (int y = 0; y < pixels.GetLength(1); y++)
            {

                //Multiply the location by a small 'frequency' value
                Vector2 location = Vector2.Create((float)frequency * x, (float)frequency * y);

                int X = (int)Math.Floor(location.X) % 255;
                int Y = (int)Math.Floor(location.Y) % 255;

                float xlocal = (float)(location.X - Math.Floor(location.X));
                float ylocal = (float)(location.Y - Math.Floor(location.Y));

                Vector2 topLeft = Vector2.Create(xlocal, ylocal);
                Vector2 topRight = Vector2.Create(xlocal - 1, ylocal);
                Vector2 bottomLeft = Vector2.Create(xlocal, ylocal - 1);
                Vector2 bottomRight = Vector2.Create(xlocal - 1, ylocal - 1);

                int topLeftValue = g[g[X] + Y];
                int topRightValue = g[g[X + 1] + Y];
                int bottomLeftValue = g[g[X] + Y + 1];
                int bottomRightValue = g[g[X + 1] + Y + 1];

                double dotTopLeft = Vector2.Dot(topLeft, getConstantVector(topLeftValue));
                double dotTopRight = Vector2.Dot(topRight, getConstantVector(topRightValue));
                double dotBottomLeft = Vector2.Dot(bottomLeft, getConstantVector(bottomLeftValue));
                double dotBottomRight = Vector2.Dot(bottomRight, getConstantVector(bottomRightValue));



                double xf = fadeFunction(xlocal);
                double yf = fadeFunction(ylocal);

                double noise = Lerp(xf,
                Lerp(yf, dotTopLeft, dotBottomLeft),
                Lerp(yf, dotTopRight, dotBottomRight));

                if (noise > 1)
                {
                    Console.WriteLine("At this pixel-");
                    Console.WriteLine("Noise: " + noise);
                    Console.WriteLine("xf & yf: " + xf + ", " + yf);
                }

                pixels[x, y] = (noise + 1) / 2;
            }
        }

        return pixels;
    }

    public Vector2 getConstantVector(int value)
    {
        Vector2 constantVector;

        constantVector = randomisedUnitVectors[value % randomisedUnitVectors.Count()];

        return constantVector;
    }
    public double[] dotProduct(Vector2[,] unitSquareVector, Vector2[,] differenceVector)
    {
        //A method returning a list of dot products in English reading order
        double[] dotProducts = new double[4];

        //Both vector arrays are 2x2 but it is easier to read and implement using for loops
        for (int y = 0; y < unitSquareVector.GetLength(0); y++)
        {
            for (int x = 0; x < unitSquareVector.GetLength(1); x++)
            {
                dotProducts[x + 2 * y] = Vector2.Dot(unitSquareVector[x, y], differenceVector[x, y]);
            }
        }

        return dotProducts;
    }

    public double fadeFunction(double t)
    {
        //Perlins improved fade function: 6^t5 -15t^4 +10t^3
        double fadeFunctionValue = 6.0 * Math.Pow(t, 5) - 15.0 * Math.Pow(t, 4) + 10.0 * Math.Pow(t, 3);
        return fadeFunctionValue;
    }

    public double Lerp(double t, double v1, double v2)
    {
        double lerp = v1 + t * (v2 - v1);

        return lerp;
    }

}

public class SeededBrownianMotion
{
    public BlockGenerationVariables[,] seededBrownianMotion(BlockGenerationVariables[,] worldArray, BlockGenerationVariables[] ores)
    {
        BlockGenerationVariables[,] seededArray = new BlockGenerationVariables[worldArray.GetLength(0), worldArray.GetLength(1)];
        seededArray = seedArray(worldArray, ores);
        //seededArray = BrownianAlgorithm(seededArray);
        return seededArray;
    }

    public BlockGenerationVariables[,] seedArray(BlockGenerationVariables[,] worldArray, BlockGenerationVariables[] ores)
    {
        //Generate a random number of seeds for each ore, depending on it's seedDensity, 
        //then randomly distribute them inside the world Array
        foreach (BlockGenerationVariables ore in ores)
        {
            int numberOfSeeds = (int)((ore.seedDensity / 100) * worldArray.Length);
            for (int i = 0; i < numberOfSeeds; i++)
            {
                Random r = new Random();
                int seedX = r.Next(0, worldArray.GetLength(0) - 1);
                int seedY = r.Next(0, worldArray.GetLength(1) - 1);
                //Creates a new class with the same parameters. If it directly equals it just passes a pointer
                BlockGenerationVariables newBlock = new BlockGenerationVariables(ore);
                newBlock.initialiseVeinList(newBlock); //Add itself to the Veinlist Array
                newBlock.identifier = i;
                worldArray[seedX, seedY] = newBlock;
            }
        }

        return worldArray;
    }

    public BlockGenerationVariables[,] brownianAlgorithm(BlockGenerationVariables[,] worldArray, int attemptCount)
    {
        //It would probably be more efficient to have a seperate array containing only the non-null blocks but I don't know a
        //readable way of doing it (ironic with the line break)
        int attempts = 0;

        while (attempts < attemptCount) //Runs until no changes have been made in that iteration.
        {
            Console.WriteLine("Iterated!");
            bool hasChangedTheArray = false;
            //Read everything from the worldArray but write to the tempArray then equalise at the end
            BlockGenerationVariables[,] tempArray = worldArray.Clone() as BlockGenerationVariables[,];

            for (int x = 0; x < worldArray.GetLength(0); x++)
            {
                for (int y = 0; y < worldArray.GetLength(1); y++)
                {
                    (BlockGenerationVariables[,] outputArray, bool hasChanged) output = brownianMotion(worldArray, tempArray, x, y);
                    tempArray = output.outputArray;
                    if (output.hasChanged && !hasChangedTheArray)
                    {
                        hasChangedTheArray = true;
                    }
                }

            }

            worldArray = tempArray.Clone() as BlockGenerationVariables[,];
            if (!hasChangedTheArray)
            {
                attempts += 1;
            }
        }

        fill(worldArray);

        return worldArray;
    }

    public (BlockGenerationVariables[,], bool) brownianMotion(BlockGenerationVariables[,] worldArray, BlockGenerationVariables[,] tempArray, int x, int y)
    {
        bool hasChanged = false;
        if (worldArray[x, y] != null)
        {
            BlockGenerationVariables block = worldArray[x, y];
            if (block.currentSingleSpread > 0 && block.oreVeinSpread > 0) //If the block/vein is allowed to spread
            {
                Random r = new Random();
                double rValue = r.NextDouble();
                if (rValue <= block.directionWeights.north)
                {
                    if (y - 1 >= 0)
                    {
                        if (tempArray[x, y - 1] == null)
                        {
                            tempArray[x, y - 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }

                    }
                }
                else if (rValue < block.directionWeights.north + block.directionWeights.northEast)
                {
                    if (x + 1 < worldArray.GetLength(0) && y - 1 >= 0)
                    {
                        if (tempArray[x + 1, y - 1] == null)
                        {
                            tempArray[x + 1, y - 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
                else if (rValue < (block.directionWeights.north + block.directionWeights.northEast + block.directionWeights.east))
                {
                    if (x + 1 < worldArray.GetLength(0))
                    {
                        if (tempArray[x + 1, y] == null)
                        {
                            tempArray[x + 1, y] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
                else if (rValue < (block.directionWeights.north + block.directionWeights.northEast + block.directionWeights.east + block.directionWeights.southEast))
                {
                    if (y + 1 < worldArray.GetLength(1) && x + 1 < worldArray.GetLength(0)) //Make sure the block is inside the array bounds
                    {
                        if (tempArray[x + 1, y + 1] == null)
                        {
                            tempArray[x + 1, y + 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }

                else if (rValue < (block.directionWeights.north + block.directionWeights.northEast + block.directionWeights.east + block.directionWeights.southEast + block.directionWeights.south))
                {
                    if (y + 1 < worldArray.GetLength(1)) //Make sure the block is inside the array bounds
                    {
                        if (tempArray[x, y + 1] == null)
                        {
                            tempArray[x, y + 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
                else if (rValue < (block.directionWeights.north + block.directionWeights.northEast + block.directionWeights.east + block.directionWeights.southEast + block.directionWeights.south + block.directionWeights.southWest))
                {
                    if (y + 1 < worldArray.GetLength(1) && x - 1 >= 0) //Make sure the block is inside the array bounds
                    {
                        if (tempArray[x - 1, y + 1] == null)
                        {
                            tempArray[x - 1, y + 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
                else if (rValue < (block.directionWeights.north + block.directionWeights.northEast + block.directionWeights.east + block.directionWeights.southEast + block.directionWeights.south + block.directionWeights.southWest + block.directionWeights.west))
                {
                    if (x - 1 >= 0) //Make sure the block is inside the array bounds
                    {
                        if (tempArray[x - 1, y] == null)
                        {
                            tempArray[x - 1, y] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
                else
                {
                    if (x - 1 >= 0 && y - 1 >= 0) //Make sure the block is inside the array bounds
                    {
                        if (tempArray[x - 1, y - 1] == null)
                        {
                            tempArray[x - 1, y - 1] = spreadBlock(worldArray, tempArray, (x, y));
                            hasChanged = true;
                        }
                    }

                }
            }
        }
        return (tempArray, hasChanged);
    }

    public BlockGenerationVariables spreadBlock(BlockGenerationVariables[,] worldArray, BlockGenerationVariables[,] tempArray, (int x, int y) location)
    {
        int x = location.x;
        int y = location.y;
        foreach (BlockGenerationVariables b in worldArray[x, y].veinList)
        {
            b.oreVeinSpread -= 1;    //Sychronise the updated ore size across all the blocks in the vein
        }
        tempArray[x, y].currentSingleSpread -= 1;
        BlockGenerationVariables newBlock = new BlockGenerationVariables(worldArray[x, y]);
        newBlock.updateVeinList(newBlock);
        return newBlock;
    }

    public Block[,] fill(Block[,] blockArray)
    {
        for (int x = 0; x < blockArray.GetLength(0); x++)
        {
            for (int y = 0; y < blockArray.GetLength(1); y++)
            {
                if (blockArray[x, y] == null)
                {
                    List<Block> blocks = new List<Block>();
                    List<int> blockCount = new List<int>();
                    for (int xLocal = x - 1; xLocal <= x + 1; xLocal++)
                    {
                        for (int yLocal = y - 1; yLocal <= y + 1; yLocal++)
                        {
                            if (xLocal >= 0 && yLocal >= 0 && xLocal < blockArray.GetLength(0) && yLocal < blockArray.GetLength(1))
                                if (blockArray[xLocal, yLocal] != null)
                                {
                                    if (blocks.Contains(blockArray[xLocal, yLocal]))
                                    {
                                        blockCount[blocks.FindIndex(u => u.color == blockArray[xLocal, yLocal].color)] += 1;
                                    }
                                    else
                                    {
                                        blocks.Add(blockArray[xLocal, yLocal]);
                                        blockCount.Add(1);
                                    }
                                }
                        }
                    }
                    if (blocks.Count != 0)
                    {
                        blockArray[x, y] = blocks[blockCount.IndexOf(blockCount.Max())];
                    }

                }
            }
        }

        return blockArray;
    }

        public BlockGenerationVariables[,] fill(BlockGenerationVariables[,] blockArray)
    {
        for (int x = 0; x < blockArray.GetLength(0); x++)
        {
            for (int y = 0; y < blockArray.GetLength(1); y++)
            {
                if (blockArray[x, y] == null)
                {
                    List<Block> blocks = new List<Block>();
                    List<BlockGenerationVariables> blockVariables = new List<BlockGenerationVariables>();
                    List<int> blockCount = new List<int>();
                    for (int xLocal = x - 1; xLocal <= x + 1; xLocal++)
                    {
                        for (int yLocal = y - 1; yLocal <= y + 1; yLocal++)
                        {
                            if(xLocal >= 0 && yLocal >= 0 && xLocal < blockArray.GetLength(0) && yLocal < blockArray.GetLength(1))
                            if (blockArray[xLocal, yLocal] != null)
                            {
                                if (blocks.Contains(blockArray[xLocal, yLocal].block))
                                {
                                    blockCount[blocks.FindIndex(u => u.color == blockArray[xLocal, yLocal].block.color)] += 1;
                                }
                                else
                                {
                                    blocks.Add(blockArray[xLocal, yLocal].block);
                                    blockVariables.Add(blockArray[xLocal, yLocal]);
                                    blockCount.Add(1);
                                }
                            }
                        }
                    }
                    if (blocks.Count != 0)
                    {
                        blockArray[x, y] = blockVariables[blockCount.IndexOf(blockCount.Max())];
                    }

                }
            }
         }

        return blockArray;
    }

}