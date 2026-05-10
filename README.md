# FYP
Hand Gesture Prototype


hand_tracker.py needs to be side of the project folder. 

Unity project folder
hand_tracker.py

=====================================================================================

In unity, 
1. Create an empty and rename to player
2. Add components to player - Character Controller, Rigidbody and Player Controller (Script)
3. Main Camera goes as child under player
4. Main Camera add component - Object Inspector (Script), Hand Tracking Receiver (Script).
5. Create an object to act as table.
6. Create another cube object and rename as "Suitcase"
7. Suitcase object to have components - Box collider, Rigidbody and Inspectable Item (Script)
8. For suitcase object, add layer and it should be layer as Inspectable
9. In Main Camera, under object inspector (Script) - Inspectable Layer = Inspectable

To start the webcam
1. In your separate IDE (VSC etc), open hand_tracker.py
2. Under terminal key in 
cd "C:\UOW\FYP" - Depends on your folder, unity folder is in C:\UOW\FYP\
python hand_tracker.py
