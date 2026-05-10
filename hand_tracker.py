import cv2
import mediapipe as mp
import socket
import json

mp_hands = mp.solutions.hands
hands = mp_hands.Hands(
    max_num_hands=1,
    min_detection_confidence=0.7,
    min_tracking_confidence=0.7
)
cap = cv2.VideoCapture(0)

sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
UNITY_IP = "127.0.0.1"
UNITY_PORT = 5052

def is_pinching(landmarks):
    """
    Thumb tip (4) close to index tip (8).
    """
    thumb = landmarks[4]
    index = landmarks[8]
    dist = ((thumb.x - index.x)**2 + (thumb.y - index.y)**2) ** 0.5
    return dist < 0.05

def is_open_palm(landmarks):
    """
    All 4 fingertips are FAR from the palm center.
    Opposite logic of grab detection.
    Also checks thumb is extended away from palm.
    """
    # Palm center = average of wrist + 4 knuckle bases
    palm_x = sum(landmarks[i].x for i in [0, 5, 9, 13, 17]) / 5
    palm_y = sum(landmarks[i].y for i in [0, 5, 9, 13, 17]) / 5

    finger_tips = [8, 12, 16, 20]
    extended_count = 0
    for tip in finger_tips:
        dist = ((landmarks[tip].x - palm_x)**2 +
                (landmarks[tip].y - palm_y)**2) ** 0.5
        if dist > 0.15:   # fingertip is FAR from palm = finger is extended
            extended_count += 1

    return extended_count >= 3   # at least 3 fingers extended

def get_palm_position(landmarks):
    """
    Returns palm center X and Y (normalized 0.0-1.0).
    Uses average of wrist + knuckle bases for stability.
    """
    xs = [landmarks[i].x for i in [0, 5, 9, 13, 17]]
    ys = [landmarks[i].y for i in [0, 5, 9, 13, 17]]
    return sum(xs) / 5, sum(ys) / 5

while cap.isOpened():
    ret, frame = cap.read()
    if not ret:
        break

    frame = cv2.flip(frame, 1)
    rgb   = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
    result = hands.process(rgb)

    data = {
        "landmarks":  [],
        "pinching":   False,
        "openPalm":   False,
        "palmX":      -1.0,   # -1 sentinel = no hand visible
        "palmY":      -1.0
    }

    if result.multi_hand_landmarks:
        hand = result.multi_hand_landmarks[0]
        mp.solutions.drawing_utils.draw_landmarks(
            frame, hand, mp_hands.HAND_CONNECTIONS
        )

        lm       = hand.landmark
        pinching = is_pinching(lm)
        openPalm = is_open_palm(lm)
        px, py   = get_palm_position(lm)

        data["landmarks"] = [{"x": l.x, "y": l.y, "z": l.z} for l in lm]
        data["pinching"]  = pinching
        data["openPalm"]  = openPalm and not pinching  # pinch takes priority
        data["palmX"]     = px
        data["palmY"]     = py

    sock.sendto(json.dumps(data).encode(), (UNITY_IP, UNITY_PORT))

    # Label on webcam window so you can see what is detected
    if data["pinching"]:
        label = "PINCH"
        color = (0, 200, 255)
    elif data["openPalm"]:
        label = "OPEN PALM - move to rotate"
        color = (0, 255, 0)
    else:
        label = "Open"
        color = (200, 200, 200)

    cv2.putText(frame, label, (10, 50),
                cv2.FONT_HERSHEY_SIMPLEX, 1, color, 2)

    cv2.imshow("Hand Tracker", frame)
    if cv2.waitKey(1) & 0xFF == ord('q'):
        break

cap.release()
cv2.destroyAllWindows()