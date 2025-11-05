import os
import re

def fix_deprecated_methods(directory):
    for root, dirs, files in os.walk(directory):
        for file in files:
            if file.endswith('.cs'):
                file_path = os.path.join(root, file)
                with open(file_path, 'r', encoding='utf-8') as f:
                    content = f.read()
                
                # Fix FindObjectOfType -> FindFirstObjectByType
                content = re.sub(r'FindObjectOfType<([^>]+)>\(\)', r'FindFirstObjectByType<\1>()', content)
                
                # Fix FindObjectsOfType -> FindObjectsByType with None sort mode
                content = re.sub(r'FindObjectsOfType<([^>]+)>\(\)', r'FindObjectsByType<\1>(FindObjectsSortMode.None)', content)
                
                with open(file_path, 'w', encoding='utf-8') as f:
                    f.write(content)
                
                print(f"Fixed: {file_path}")

# Run the fix
fix_deprecated_methods(r"c:\Users\jjdyi\OneDrive\Documents\job_stuff\unity_mobile_game_app_1\Assets\Scripts")
print("All deprecated methods fixed!")