@echo off
echo Setting up Git repository...

git config --global user.name "Your Name"
git config --global user.email "your.email@example.com"

echo Initializing repository...
git init

echo Adding all files...
git add .

echo Creating first commit...
git commit -m "Unity Mobile Roguelike Game - Initial commit with level-up system, character classes, and upgrades"

echo Setting main branch...
git branch -M main

echo Add your GitHub repository URL below:
echo git remote add origin https://github.com/YOUR_USERNAME/YOUR_REPO_NAME.git
echo git push -u origin main --force

pause
echo.
echo INSTRUCTIONS:
echo 1. Create a new repository on GitHub.com
echo 2. Copy the repository URL
echo 3. Replace YOUR_USERNAME and YOUR_REPO_NAME in the commands above
echo 4. Run those two commands in this terminal
echo.
pause