using System;

namespace HorrorAudio
{
    public sealed class SampleShuffle
    {
        readonly int[] bag;
        readonly Random random;
        int cursor, last=-1;
        public SampleShuffle(int count,int seed)
        {
            if(count<2)throw new ArgumentOutOfRangeException(nameof(count));
            bag=new int[count];random=new Random(seed);cursor=count;
        }
        public int Next()
        {
            if(cursor==bag.Length)
            {
                for(int i=0;i<bag.Length;i++)bag[i]=i;
                for(int i=bag.Length-1;i>0;i--){int j=random.Next(i+1);int temp=bag[i];bag[i]=bag[j];bag[j]=temp;}
                if(bag[0]==last){int j=random.Next(1,bag.Length);int temp=bag[0];bag[0]=bag[j];bag[j]=temp;}
                cursor=0;
            }
            last=bag[cursor++];return last;
        }
    }
}
