Feature: An intermediary passes a donation to another intermediary
	In order to bring the donations where they are needed
	As an intermediary
	I want to pass the donations I hold to another intermediary (scenario INT → INT → AB)

Background:
	Given the intermediary "FoodBank"
	And the intermediary "Shelter"
	And "Alice" published the "Blanket" offer "10 blankets" at latitude 45.764 and longitude 4.8357
	And "FoodBank" collected the offer "10 blankets"

Scenario: An intermediary republishes a donation collected by another intermediary
	Given "Carol" reported a Soul In Need at latitude 45.75 and longitude 4.85 needing "Blanket"
	When "FoodBank" republishes the offer "10 blankets" at latitude 45.76 and longitude 4.84
	And "Shelter" reserves the offer "10 blankets"
	And "FoodBank" hands the offer "10 blankets" over
	And "Shelter" distributes the offer "10 blankets" to the "Blanket" need
	Then the offer "10 blankets" is "Distributed"
	And the offer "10 blankets" went through "Alice > FoodBank > Shelter"

Scenario: An offer already reserved cannot be reserved again
	Given the intermediary "Church"
	And "FoodBank" republishes the offer "10 blankets" at latitude 45.76 and longitude 4.84
	And "Shelter" reserves the offer "10 blankets"
	When "Church" reserves the offer "10 blankets"
	Then the request is rejected by a business rule

Scenario: Only the holder can hand an offer over
	Given "FoodBank" republishes the offer "10 blankets" at latitude 45.76 and longitude 4.84
	And "Shelter" reserves the offer "10 blankets"
	When "Shelter" hands the offer "10 blankets" over
	Then the request is rejected as forbidden
