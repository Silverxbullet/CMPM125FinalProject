using UnityEngine;

namespace Badgewood
{
    public static class CampIcons
    {
        private static readonly Sprite[] icons = new Sprite[7];
        public static Sprite Get(int index)
        {
            if (icons[index] != null) return icons[index];
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Camp achievement " + index, filterMode = FilterMode.Bilinear };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f - size / 2f) / (size / 2f), v = (y + 0.5f - size / 2f) / (size / 2f);
                float d = Mathf.Sqrt(u * u + v * v);
                bool mark = d > 0.84f && d < 0.93f;
                switch (index)
                {
                    case 0: // Bird, with two lifted wings and a beak.
                        mark |= u*u/0.20f + v*v/0.07f < 1f;
                        mark |= Triangle(u,v,-0.16f,0.05f,-0.68f,0.47f,-0.50f,-0.14f);
                        mark |= Triangle(u,v,0.04f,0.07f,0.42f,0.60f,0.49f,0.05f);
                        mark |= Circle(u,v,0.38f,0.09f,0.18f) || Triangle(u,v,0.49f,0.15f,0.69f,0.05f,0.48f,-0.02f); break;
                    case 1:
                        mark |= Triangle(u,v,-0.49f,-0.35f,0.03f,0.65f,0.40f,-0.35f);
                        mark |= Triangle(u,v,-0.43f,-0.33f,-0.46f,0.31f,0.13f,-0.33f);
                        mark |= Mathf.Abs(v+0.53f)<0.065f && Mathf.Abs(u)<0.58f; break;
                    case 2:
                        mark |= Mathf.Abs(Mathf.Sqrt(u*u+(v-0.16f)*(v-0.16f))-0.36f)<0.075f;
                        mark |= Mathf.Abs(v+0.38f+0.045f*Mathf.Sin(u*14f))<0.035f && Mathf.Abs(u)<0.61f;
                        mark |= Mathf.Abs(v+0.54f+0.045f*Mathf.Sin(u*14f))<0.035f && Mathf.Abs(u)<0.61f; break;
                    case 3:
                        mark |= Mathf.Abs(u)<0.055f && v>-0.20f && v<0.42f;
                        mark |= Mathf.Abs(Mathf.Sqrt(u*u+(v-0.45f)*(v-0.45f))-0.15f)<0.05f;
                        mark |= Mathf.Abs(u)<0.22f && v< -0.14f && v> -0.48f;
                        mark |= Triangle(u,v,-0.22f,-0.45f,0.22f,-0.45f,0,-0.68f); break;
                    case 4:
                        mark |= Star(u,v,-0.46f,0,0.26f) || Star(u,v,0,0.20f,0.31f) || Star(u,v,0.46f,0,0.26f); break;
                    case 5:
                        mark |= Mathf.Abs(u)/0.49f+Mathf.Abs(v)/0.65f<1f; break;
                    default:
                        mark |= Circle(u,v,0,0,0.30f);
                        mark |= Mathf.Abs(u)<0.07f && Mathf.Abs(v)<0.63f;
                        mark |= Mathf.Abs(v)<0.07f && Mathf.Abs(u)<0.63f;
                        mark |= Mathf.Abs(u-v)<0.09f && Mathf.Abs(u)<0.45f && Mathf.Abs(v)<0.45f;
                        mark |= Mathf.Abs(u+v)<0.09f && Mathf.Abs(u)<0.45f && Mathf.Abs(v)<0.45f; break;
                }
                pixels[y*size+x] = mark ? Color.white : Color.clear;
            }
            texture.SetPixels(pixels); texture.Apply();
            return icons[index] = Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(0.5f,0.5f),128f);
        }
        private static bool Circle(float x,float y,float cx,float cy,float r) => (x-cx)*(x-cx)+(y-cy)*(y-cy)<r*r;
        private static bool Triangle(float x,float y,float ax,float ay,float bx,float by,float cx,float cy)
        {
            float d1=(x-bx)*(ay-by)-(ax-bx)*(y-by),d2=(x-cx)*(by-cy)-(bx-cx)*(y-cy),d3=(x-ax)*(cy-ay)-(cx-ax)*(y-ay);
            return !((d1<0||d2<0||d3<0)&&(d1>0||d2>0||d3>0));
        }
        private static bool Star(float x,float y,float cx,float cy,float r)
        {
            x-=cx; y-=cy; float angle=Mathf.Atan2(y,x)-Mathf.PI/2f;
            float radius=Mathf.Sqrt(x*x+y*y);
            return radius<r*(0.57f+0.43f*Mathf.Cos(angle*5f));
        }
    }
}
