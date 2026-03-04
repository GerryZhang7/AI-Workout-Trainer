using System;
using System.Collections.Generic;

namespace SmartWorkoutAssistant
{
    class Exercise
    {
        public List<int> frames { get; set; }

        public List<BodyV> body { get; set; }

        public Exercise()
        {
            this.frames = new List<int> { };
            this.body = new List<BodyV> { };
        }

        public Exercise(List<int> mframes,List<BodyV> mbody)
        {
            this.body = mbody;
            this.frames = mframes;
        }
    }
}
