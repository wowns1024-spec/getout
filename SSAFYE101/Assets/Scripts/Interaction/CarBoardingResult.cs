namespace GetOut.Interaction
{
    // 자동차 탑승 요청의 판정 결과. 승인 시 배정된 좌석 순번을 함께 돌려준다
    // (0 = 조수석, 이후는 뒷좌석 탑승 순서).
    //
    // SeatIndex는 탑승 순간의 값이다 — 앞사람이 하차하면 좌석이 당겨지므로
    // 이후의 실제 좌석은 CarSeats.Occupants / TryGetFrontPassenger로 읽어야 한다.
    public readonly struct CarBoardingResult
    {
        public readonly bool Allowed;
        public readonly CarBoardingDenyReason Reason;
        public readonly int SeatIndex;

        private CarBoardingResult(bool allowed, CarBoardingDenyReason reason, int seatIndex)
        {
            Allowed = allowed;
            Reason = reason;
            SeatIndex = seatIndex;
        }

        public static CarBoardingResult Allow(int seatIndex) =>
            new CarBoardingResult(true, CarBoardingDenyReason.None, seatIndex);

        public static CarBoardingResult Deny(CarBoardingDenyReason reason) =>
            new CarBoardingResult(false, reason, -1);
    }
}
