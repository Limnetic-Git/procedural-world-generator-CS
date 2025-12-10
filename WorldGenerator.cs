public class World {
    int seed;
    int size; 
    Random random;
    public int[,] world;
    public int[,] only_rivers;
    public List<int[]> bioms_blocks; 

 

    public World(int seed, int size) {
       this.seed = seed;
       this.size = size;
       this.random = new Random(seed);
       Console.WriteLine($"Debug: WORLD SEED - {seed}");
       
    }
 
    
    /// Генерирует мир
    public void Generate() {
        InitNoise();
        for (int i = 0; i < 20; i++) {
            SmoofIteration();
        }
        //GenerateBeach();
        GenerateBioms(5);
        for (int i = 0; i < size + 30; i++) {
            GrowBioms();
        }
        
        GenerateRivers();
        UpscaleRivers(); 
        
        RiversSmoofIteration();
        
        ResetIslands();
        ResetBioms();
    
        GenerateBioms(4);
        for (int i = 0; i < size + 30; i++) {
            GrowBioms();
        }
        GenerateBeach();
        PrintRivers();
        GenerateRiversMouths();
        
        //PrintWorld();
    }
    
    /// Забивает массив world случайно (чем ближе клетка к центру, тем выше шанс что она будет землёй)
    private void InitNoise() {
        int center = size / 2;
        world = new int[size, size];
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                
                int dist = (int)MathEx.Hypot(new Vector2(x - center, y - center));
                int max_chance = (int)MathEx.Hypot(new Vector2(0 - center, 0 - center));
                int land_chance = max_chance - dist;

                int r = random.Next(0, max_chance);
                if (r <= land_chance) {
                    world[x, y] = 1; 
                }
                else {
                    world[x, y] = 0;    
                }    
            }     
        }
    }
    
    private void SmoofIteration() {
        int[,] step_world = world;//new int[size, size];
        
        //Array.Copy(step_world, world, size);
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                step_world[x, y] = CaluculateNextForm(world, x, y);
            }
        }
        world = step_world;
        
    }
    

    /// Считает количество земли вокруг блока
    private int CountNeighbours(int[,] world, int x, int y) {
        int waterCount = 0;

        for (int dx = -1; dx <= 1; dx++) {
            for (int dy = -1; dy <= 1; dy++) {
                if (dx == 0 && dy == 0) continue; 
                
                int nx = x + dx;
                int ny = y + dy;
            
                if (nx < 0 || nx >= size || ny < 0 || ny >= size) {
                    waterCount++;
                }
                else if (world[nx, ny] == 0) {
                    waterCount++;
                }
            }
        }
        
        return 8 - waterCount;
    }
    
    
  
    /// Расчитывает каким блок должен быть после итерации
    private int CaluculateNextForm(int[,] world, int x, int y) {
        int n = CountNeighbours(world, x, y);
        if (n >= 5) return 1;
        if (n <= 3) return 0;
        return world[x, y];
   
    }
    
    /// Создаёт пляж (песок на берегу океана)
    private void GenerateBeach() {
        int[,] step_world = new int[size, size];
        Array.Copy(world, step_world, size * size);
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                if (world[x, y] != 0 && world[x, y] != 2) {
                    int n = CountNeighbours(world, x, y);
                    //Сonsole.WriteLine(n);
                    
                    if (n != 8) {
                        step_world[x, y] = 3;
                    }
                    //else {step_world[x, y] = 1;}
                }
                
            }
        }
        world = step_world;
    }
    
 
    private void RiversSmoofIteration() {
        int[,] step_only_rivers = only_rivers;//new int[size, size];
        
        //Array.Copy(step_world, world, size);
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                
                int next_form = CaluculateNextForm(only_rivers, x, y);
                if (next_form == 1) {next_form = 2;}
                
                step_only_rivers[x, y] = next_form;
            }
        }
        only_rivers = step_only_rivers;
    }
    
    /// Выводит мир в консоль (нужно для дебага)
    private void PrintWorld() {
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                Console.WriteLine(world[x, y]);
            }
        }
    }
    
    public void GenerateBioms(int bioms_count) {
        int[] bioms_list = { 4, 4, 5, 6 };
 
        bioms_blocks = new List<int[]>();
    
        for (int i = 0; i < bioms_count; i++) {
            int biom_cluster_type = i + 4;
            if (bioms_count == bioms_list.Length) {
                biom_cluster_type = bioms_list[i];
            }
     
            int random_x = random.Next(0, size - 1);
            int random_y = random.Next(0, size - 1);
            while (world[random_x, random_y] != 1) {
                random_x = random.Next(0, size - 1);
                random_y = random.Next(0, size - 1);
            }
            int[] biom_cluster = [random_x, random_y, biom_cluster_type];
            
            bioms_blocks.Add(biom_cluster);
        }
    }
  
       
    private void GrowBioms() {
        int[,] step_world = new int[size, size];
        Array.Copy(world, step_world, size * size);
        
        List<int[]> blocksToRemove = new List<int[]>();
        List<int[]> blocksToAdd = new List<int[]>();
        
        for (int i = 0; i < bioms_blocks.Count; i++) {
            step_world[bioms_blocks[i][0], bioms_blocks[i][1]] = bioms_blocks[i][2];
            
            bool[] alive_blocks_near = CheckAliveBlocksAround(world, bioms_blocks[i][0], bioms_blocks[i][1]);
            
            if (!alive_blocks_near.Any(x => x)) {
                blocksToRemove.Add(bioms_blocks[i]);
            }
            else {
                if (alive_blocks_near[0]) {
                    int[] new_biom_block = [bioms_blocks[i][0] - 1, bioms_blocks[i][1], bioms_blocks[i][2]];
                    blocksToAdd.Add(new_biom_block);
                }
                if (alive_blocks_near[1]) {
                    int[] new_biom_block = [bioms_blocks[i][0] + 1, bioms_blocks[i][1], bioms_blocks[i][2]];
                    blocksToAdd.Add(new_biom_block);
                }
                if (alive_blocks_near[2]) {
                    int[] new_biom_block = [bioms_blocks[i][0], bioms_blocks[i][1] - 1, bioms_blocks[i][2]];
                    blocksToAdd.Add(new_biom_block);
                }
                if (alive_blocks_near[3]) {
                    int[] new_biom_block = [bioms_blocks[i][0], bioms_blocks[i][1] + 1, bioms_blocks[i][2]];
                    blocksToAdd.Add(new_biom_block);
                }
            }
        }
    
        foreach (var block in blocksToRemove) {
            bioms_blocks.Remove(block);
        }
    
        foreach (var newBlock in blocksToAdd) {
            if (!bioms_blocks.Any(b => b[0] == newBlock[0] && b[1] == newBlock[1])) {
                if (world[newBlock[0], newBlock[1]] == 1) {
                    // шум для границ биомов
                    int r = random.Next(1, 5); 
                    if (r < 4) {
                        bioms_blocks.Add(newBlock);
                    }
                }
            }
        }
        
        world = step_world;
    }
    
    
    private bool[] CheckAliveBlocksAround(int[,] step_world, int x, int y) {
        bool[] dirs = { false, false, false, false };

        if (x != 0) {if (step_world[x - 1, y] == 1) {dirs[0] = true;}}
        if (x != size) {if (step_world[x + 1, y] == 1) {dirs[1] = true;}}
        if (y != 0) {if (step_world[x, y - 1] == 1) {dirs[2] = true;}}
        if (y != size) {if (step_world[x, y + 1] == 1) {dirs[3] = true;}}
        
        return dirs;
        
    }
    
    
    private void GenerateRiversMouths() {
        int[,] step_world = new int[size, size];
        Array.Copy(world, step_world, size * size);
        
        for (int x = 0; x < size - 1; x++) {
            for (int y = 0; y < size - 1; y++) {
                if (world[x, y] == 3) {
                    if (CheckBlockAround(world, 2, x, y)) {step_world[x, y] = 2;}
                }
                
            }
        }
        world = step_world;
    }
 
    
    
    private void PrintRivers() {
        for (int x = 0; x < size - 1; x++) {
            for (int y = 0; y < size - 1; y++) {
                if (only_rivers[x, y] == 2) {
                    world[x, y] = 2;
                }
            }
        }
    } 
    
    public bool CheckBordersBiome(int x, int y) {
        if (world[x, y] != 0) {
            
            if (x != 0) {
                if (world[x - 1, y] != world[x, y] && world[x - 1, y] != 0 && only_rivers[x - 1, y] != 2 ) {return true;}
            }
            if (x != size - 1) {
                if (world[x + 1, y] != world[x, y] && world[x + 1, y] != 0 && only_rivers[x + 1, y] != 2) {return true;}
            }
            if (y != 0) {
                if (world[x, y - 1] != world[x, y] && world[x, y - 1] != 0 && only_rivers[x, y - 1] != 2) {return true;}
            }
            if (y != size - 1) {
                if (world[x, y + 1] != world[x, y] && world[x, y + 1] != 0 && only_rivers[x, y + 1] != 2) {return true;}
            }
        }
        return false;
    }
    
    public void GenerateRivers() {  
        only_rivers = new int[size, size];
        for (int x = 0; x < size; x++) {
            for (int y = 0; y < size; y++) {
                if (CheckBordersBiome(x, y)) {
                    only_rivers[x, y] = 2;
                }
            }   
        }
    } 
    
    private void UpscaleRivers() {
        int[,] step_only_rivers = new int[size, size];
        Array.Copy(only_rivers, step_only_rivers, size * size);
        
        for (int x = 0; x < size - 1; x++) {
            for (int y = 0; y < size - 1; y++) {
                if (CheckBlockAround(only_rivers, 2, x, y)) {
                    step_only_rivers[x, y] = 2;
                }
            }
          
        }  
        only_rivers = step_only_rivers;
    
    }
    
    private bool CheckBlockAround(int[,] world, int block, int x, int y) {
        if (x != 0) {
            if (world[x - 1, y] == block) {return true;}
        }
        if (x != size - 1) {
            if (world[x + 1, y] == block) {return true;}
        }
        if (y != 0) {
            if (world[x, y - 1] == block) {return true;}
        }
        if (y != size - 1) {
            if (world[x, y + 1] == block) {return true;}
        }

        return false;
    }
    
    private void ResetBioms() {
        for (int x = 0; x < size - 1; x++) {
            for (int y = 0; y < size - 1; y++) {
                //if (world[x, y] == 2) {world[x, y] = 0;}
                if (world[x, y] >= 3) {world[x, y] = 1;}
            }
        }
    }
    
    private void ResetIslands() {
        for (int x = 0; x < size - 1; x++) {
            for (int y = 0; y < size - 1; y++) {
                if (world[x, y] == 1) {world[x, y] = 0;}
            }
        }
    }
}


