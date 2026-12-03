using System;
using Badgewood;

public static class CampRunStateChecks
{
    private static int checks;
    private static void Check(bool condition,string message){checks++;if(!condition)throw new Exception(message);}
    public static void Main()
    {
        // Every activity order must end exactly once and freeze the recorded completion time.
        int orders=0;
        for(int a=0;a<4;a++)for(int b=0;b<4;b++)for(int c=0;c<4;c++)for(int d=0;d<4;d++)
        {
            if(a==b||a==c||a==d||b==c||b==d||c==d)continue;
            CampRunState run=new CampRunState();
            int[] order={a,b,c,d};
            for(int i=0;i<4;i++)
            {
                run.Tick(10,true);Check(run.AwardBadge((CampBadge)order[i]),"First badge award failed");
                Check(!run.AwardBadge((CampBadge)order[i]),"Duplicate badge award accepted");
                Check(run.Completed==(i==3),"Run completed before four different badges");
            }
            Check(run.BadgeCount==4,"Incorrect badge count");run.Tick(100,true);
            Check(run.ElapsedSeconds==40,"Completion time changed after the fourth badge");orders++;
        }
        Check(orders==24,"Missing completion permutations");
        CampRunState clock=new CampRunState();clock.Tick(12.5,true);clock.Tick(999,false);clock.Tick(-10,true);clock.Tick(double.NaN,true);clock.Tick(double.PositiveInfinity,true);
        Check(clock.ElapsedSeconds==12.5,"Paused/invalid time was counted");
        CampRunState perfect=new CampRunState();
        for(int i=0;i<3;i++){perfect.DiveLaunched(i);perfect.DiveCleared(i);}
        Check(perfect.Flawless,"Three first attempts did not unlock flawless");
        perfect.DiveLaunched(0);perfect.DiveCleared(0);Check(perfect.Flawless,"A replay revoked an already completed first-attempt challenge");
        for(int failed=0;failed<3;failed++)
        {
            CampRunState run=new CampRunState();
            for(int i=0;i<3;i++){run.DiveLaunched(i);if(i==failed)run.DiveLaunched(i);run.DiveCleared(i);}
            Check(!run.Flawless,"A retry incorrectly qualified as a first attempt");
        }
        CampRunState hunt=new CampRunState();hunt.SetScavengerGoal(4);
        Check(hunt.FoundScavengerItem("Blue"),"First item rejected");
        Check(!hunt.FoundScavengerItem("Blue"),"Repeated item counted twice");
        Check(hunt.HasScavengerItem("Blue"),"Return-visit lookup lost found items");
        hunt.FoundScavengerItem("Pink");hunt.FoundScavengerItem("Brown");hunt.FoundScavengerItem("Yellow");
        Check(hunt.ScavengerCount==4,"Hunt item total incorrect");
        Check(!hunt.FoundScavengerItem("Other"),"Hunt exceeded its goal");
        Check(!hunt.Completed,"A scavenger collection incorrectly completed the entire stay");
        CampRunState fresh=new CampRunState();Check(fresh.BadgeCount==0&&fresh.ScavengerCount==0&&fresh.ElapsedSeconds==0&&!fresh.Flawless,"A new stay retained previous run state");
        Console.WriteLine("Passed "+checks+" progression checks, including all 24 badge orders.");
    }
}
