import json

import tkinter as tk
from tkinter import filedialog

def main():
    root = tk.Tk()
    root.withdraw()
    file_path = filedialog.askopenfilename()
    jsonFile = open(file_path)
    jsonData = json.load(jsonFile)
    bodyArray = jsonData['body']
    for frame in bodyArray:
        if frame.get('bones'):
            bonesArray = frame.get('bones')
            for i in range(17,24):
                bonesArray[i]['Length'] = 0
                bonesArray[i]['LengthSquared'] = 0
                bonesArray[i]['X'] = 0
                bonesArray[i]['Y'] = 0
                bonesArray[i]['Z'] = 0
    
    new_path = file_path.replace(".json","_Null.json")
    with open(new_path, 'w') as file:
        json.dump(jsonData, file)
    jsonFile.close()

if __name__ == "__main__":
    main()