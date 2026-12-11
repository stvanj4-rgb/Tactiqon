# Game source

Game code will be organized into these layers as they are implemented:
- Domain
- Simulation
- Application
- Infrastructure
- Presentation
- Input
- Shared

Keep football rules and simulation independent from Unity presentation code. Add code only when its responsibility and tests are clear.