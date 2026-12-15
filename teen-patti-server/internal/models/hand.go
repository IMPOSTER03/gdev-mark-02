package models

type HandRank int

const (
	HighCard HandRank = iota + 1
	Pair
	Color
	Sequence
	PureSequence
	Trail
)

type HandResult struct {
	Rank        HandRank `json:"rank"`
	TieBreakers []int    `json:"tieBreakers"`
}

func (h HandRank) String() string {
	switch h {
	case HighCard:
		return "High Card"
	case Pair:
		return "Pair"
	case Color:
		return "Color"
	case Sequence:
		return "Sequence"
	case PureSequence:
		return "Pure Sequence"
	case Trail:
		return "Trail"
	default:
		return "Unknown"
	}
}
