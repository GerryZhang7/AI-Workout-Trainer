# AI Smart Workout Trainer

**ECE Final Year Design Project**

During the COVID-19 pandemic, purchases of home gym equipment increased by **170%**, accompanied by a **48% rise in at-home workout injuries**. Research shows that over **one third of exercise-related injuries are caused by overexertion**, with **improper form and posture** being a leading contributor. When working out alone, it is difficult for individuals to evaluate their own technique in real time. While personal trainers provide guidance, they are expensive and not scalable, and prerecorded online workouts cannot provide personalized feedback.

The **AI Smart Workout Trainer** addresses this problem by providing **real-time posture analysis and corrective feedback** during strength training exercises. The system leverages a **computer vision pipeline and skeletal pose estimation** to analyze user movements and compare them against ideal biomechanical patterns.

Using a **Microsoft Kinect depth sensor**, the system captures the user's **3D skeletal joint positions** and feeds them into a **machine learning posture classification model**. The model evaluates body alignment, detects deviations from proper form, and generates corrective feedback in real time. The feedback is then visualized on a **full-length smart mirror interface**, overlaying the user's reflection with guidance to help adjust posture and optimize movement.

## Key Features

- **Real-time pose estimation** using depth-sensing hardware  
- **Machine learning–based posture classification and correction**
- **Computer vision–driven skeletal tracking**
- **Low-latency feedback pipeline for interactive coaching**
- **Adaptive posture modeling to accommodate different body types**

By combining **AI-powered movement analysis, human pose estimation, and real-time visual feedback**, this system creates an accessible and scalable alternative to traditional personal training. The goal is to **reduce injury risk, improve exercise efficiency, and provide personalized guidance for at-home fitness environments**.

One of the primary engineering challenges in this project was building a **robust real-time inference pipeline** capable of providing accurate posture feedback across users with varying body proportions, movement speeds, and environmental conditions, while maintaining a smooth and intuitive user experience.

## Demo

[Watch a Demo](https://www.linkedin.com/posts/geraldz_smart-workout-trainer-is-one-example-of-the-activity-7043339705077178368-SWDt?utm_source=share&utm_medium=member_desktop&rcm=ACoAACCfUxsBxAMyWDcybP1h9l8Oc1eNfrhmODY)
