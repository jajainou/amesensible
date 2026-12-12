Feature: A Sensitive Soul helps a Soul In Need
	In order to help a Soul In Need
	As a Sensitive Soul
	I want to find the Souls In Need around me and fulfil their needs (scenario AS → AB)

Scenario: The Souls In Need close to my position are listed
	Given Souls In Need at about 1, 1100 and 11000 meters of latitude 3.139004 and longitude 101.686854
	When "Alice" searches Souls In Need within 2000 meters of latitude 3.139004 and longitude 101.686854
	Then 2 Souls In Need are listed
	And they are all within 2000 meters

Scenario: A Sensitive Soul takes charge of a need and fulfils it
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" takes charge of the "Food" need
	And "Bob" fulfils the "Food" need
	Then the Soul In Need has a "Fulfilled" "Food" need
	And the impact counts 1 Soul In Need helped

Scenario: A need taken charge of by someone else cannot be fulfilled
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	And "Bob" took charge of the "Food" need
	When "Carol" fulfils the "Food" need
	Then the request is rejected as forbidden

Scenario: A Sensitive Soul gives one of its offers directly to a Soul In Need
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Clothing"
	And "Bob" published the "Clothing" offer "Winter coat" at latitude 3.139 and longitude 101.6868
	When "Bob" distributes the offer "Winter coat" to the "Clothing" need
	Then the offer "Winter coat" is "Distributed"
	And the Soul In Need has a "Fulfilled" "Clothing" need

Scenario: A need must be taken charge of before being fulfilled
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" fulfils the "Food" need
	Then the request is rejected by a business rule
	And the Soul In Need has an "Open" "Food" need
