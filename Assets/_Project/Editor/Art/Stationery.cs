using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static Mesh WritingPaper()
        {
            const int w = 51, h = 49;
            var vertices = new Vector3[w*h];
            var triangles = new int[(w-1)*(h-1)*6];
            int k = 0;
            for (int j=0; j<h; ++j)
            for (int i=0; i<w; ++i)
            {
                float u = i/(w-1f), v = j/(h-1f);
                float x = 2*u-1, y = 2*v-1;
                int index = j*w+i;
                float curl = .069f*Mathf.Pow(Mathf.Max(0,(x-y)*.5f),11)+.055f*Mathf.Pow(Mathf.Abs(y),17);
                float crease = .009f*Mathf.Exp(-Mathf.Abs(y-.04f)*45);
                float nib = .011f*Mathf.PerlinNoise(9+i*.82f,j*.768f);
                vertices[index] = P(1.219f*x+x*nib,.007f+curl+crease,1.171f*y+y*nib);
                if (i==0 || j==0) continue;
                triangles[k++]=index-w-1;
                triangles[k++]=index-1;
                triangles[k++]=index;
                triangles[k++]=index;
                triangles[k++]=index-w;
                triangles[k++]=index-w-1;
            }
            var sheet = new Mesh {vertices=vertices,triangles=triangles};
            sheet.RecalculateNormals();
            sheet.RecalculateBounds();
            return sheet;
        }

        void LetterDetails(Transform sheet)
        {
            Draw(sheet,"Laid paper",Shape("Letter stock",WritingPaper),"Paper");
            Engrave(sheet,"Fold","Card",P(0,.0168f,.04f),p => p.Stroke(.0034f,P(-1.164f,0,0),P(1.174f,0,0)));
            Box(sheet,"Black silk","Silk",P(.938f,.061f,-.893f),P(.092f,.009f,.862f),.007f,.003f,P(4,45,0));

            var sprig = Group(sheet,"Pressed flowers",P(-.505f,.028f,-.772f),P(0,78,0));
            Rod(sprig,"Stem","Stem",.008f,P(0,0,-.419f),P(-.024f,0,-.21f),P(0,0,0),P(.042f,0,.17f),P(.043f,0,.332f));
            Rod(sprig,"Spray","Stem",.006f,P(.004f,.002f,0),P(-.083f,.004f,.068f),P(-.146f,0,.228f));
            for (int i=0; i<6; ++i)
            {
                var p = P(i%2==0?.063f:-.069f,.004f,-.146f+i*.048f);
                var leaf = Disk(sprig,"Leaf","Stem",p,.062f,.007f,.002f,12,P(0,i%2==0?51:-47,0));
                leaf.localScale = P(.286f,1,1.547f);
            }
            for(int i=0; i<5; ++i)
            {
                Vector3 centre = new[]{P(.045f,.011f,.306f),P(-.14f,.01f,.229f),P(.112f,.009f,.179f),
                    P(.001f,.016f,.183f),P(-.103f,.014f,.116f)}[i];
                for(int j=0;j<5;++j)
                {
                    var petal = Disk(sprig,"Petal","Petal",centre+At(j*72,.037f),.027f,.009f,.003f,12,P(0,j*72,0));
                    petal.localScale = P(.88f,1,1.233f);
                }
                Disk(sprig,"Pollen","Oak",centre+Vector3.up*.007f,.023f,.009f,.003f,16);
            }
            Fuse(sprig,"Pressed flowers");
        }
    }
}
