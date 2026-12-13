Feature: Donate through an intermediary
	In order to give my surplus to Souls In Need I do not meet
	As a Sensitive Soul
	I want an intermediary to collect my donation and redistribute it (scenario AS → INT → AB)

Background:
	Given the intermediary "Restos"
	And "Alice" published the "Food" offer "Pasta 5 kg" at latitude 50.8503 and longitude 4.3517

Scenario: An intermediary collects a donation and gives it to a Soul In Need
	Given "Carol" reported a Soul In Need at latitude 50.851 and longitude 4.352 needing "Food"
	When "Restos" reserves the offer "Pasta 5 kg"
	And "Alice" hands the offer "Pasta 5 kg" over
	Then the offer "Pasta 5 kg" is "InStock" at "Restos"
	When "Restos" distributes the offer "Pasta 5 kg" to the "Food" need
	Then the offer "Pasta 5 kg" is "Distributed"
	And the Soul In Need has a "Fulfilled" "Food" need
	And the offer "Pasta 5 kg" went through "Alice > Restos"

Scenario: The intermediary who reserved an offer sees its exact pickup position
	When "Restos" reserves the offer "Pasta 5 kg"
	Then "Restos" sees the exact pickup position of the offer "Pasta 5 kg"

Scenario: Only an intermediary can reserve an offer
	When "Bob" reserves the offer "Pasta 5 kg"
	Then the request is rejected as forbidden

Scenario: An offer cannot fulfil a need of another category
	Given "Carol" reported a Soul In Need at latitude 50.851 and longitude 4.352 needing "Clothing"
	When "Alice" distributes the offer "Pasta 5 kg" to the "Clothing" need
	Then the request is rejected by a business rule

Scenario: The offers matching a need are suggested
	Given "Carol" reported a Soul In Need at latitude 50.851 and longitude 4.352 needing "Food"
	When "Restos" looks for offers matching the "Food" need within 5000 meters
	Then the offer "Pasta 5 kg" is suggested

# Handover code

Scenario: Only the intermediary knows the code which confirms the handover
	When "Restos" reserves the offer "Pasta 5 kg"
	Then only "Restos" sees the handover code of the offer "Pasta 5 kg", not "Alice"

Scenario: A donor cannot declare a handover which did not happen
	Given "Restos" reserves the offer "Pasta 5 kg"
	When "Alice" hands the offer "Pasta 5 kg" over with a wrong code
	Then the request is rejected by a business rule
	And the offer "Pasta 5 kg" is still "Reserved"
