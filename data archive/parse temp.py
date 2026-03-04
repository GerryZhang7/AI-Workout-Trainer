from asyncio.windows_events import NULL
import json

def main():
    jsonFile = open('exercise1.json', 'r+')
    jsonData = jsonFile.read()
    print("Hello World!")
    index = 0
    bodyArray = jsonData['body']
    indexFrame = 0
    for frame in bodyArray:
        indexFrame+= 1
        indexBone = 0
        if frame.get('bones'):
            indexBone += 1
            bonesArray = frame.get('bones')
            bonesUpdate = bonesArray[-6:]
            for bone in bonesUpdate:
                bone['X'] = None
                bone['Y'] = None
                bone['Z'] = None
            print(bonesUpdate)
            # print(bonesArray, '\n', indexFrame, indexBone, '\n')
    print("end of file", indexFrame, indexBone)
    jsonFile.close()

if __name__ == "__main__":
    main()