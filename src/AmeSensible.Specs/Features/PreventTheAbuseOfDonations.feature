Feature: Prevent the abuse of donations
	In order to make sure the donations reach the Souls In Need rather than being sold
	As a Sensitive Soul
	I want every donation received by an intermediary to be accounted for, without asking anything to the Souls In Need

Background:
	Given the administrator "Admin"
	And "Restos" is an approved intermediary
	And "Alice" published the "Food" offer "Pasta 5 kg" at latitude 50.8503 and longitude 4.3517

# What became of the donation

Scenario: An intermediary cannot make a donation it received disappear
	Given "Restos" collected the offer "Pasta 5 kg"
	When "Restos" withdraws the offer "Pasta 5 kg"
	Then the request is rejected by a business rule
	And the offer "Pasta 5 kg" is still "InStock"

Scenario: A donation published again cannot be withdrawn either
	Given "Restos" collected the offer "Pasta 5 kg"
	And "Restos" republishes the offer "Pasta 5 kg" at latitude 50.85 and longitude 4.35
	When "Restos" withdraws the offer "Pasta 5 kg"
	Then the request is rejected by a business rule

Scenario: The donor can withdraw an offer nobody received
	When "Alice" withdraws the offer "Pasta 5 kg"
	Then the offer "Pasta 5 kg" is "Withdrawn"

Scenario: An intermediary distributes a donation through its distribution point
	Given "Restos" declared the distribution point "Soup kitchen" distributing "Food" at latitude 50.85 and longitude 4.35
	And "Restos" collected the offer "Pasta 5 kg"
	When "Restos" distributes the offer "Pasta 5 kg" at the distribution point "Soup kitchen"
	Then the offer "Pasta 5 kg" is "Distributed"

Scenario: A donation cannot be distributed through the point of someone else
	Given the intermediary "FoodBank"
	And "FoodBank" declared the distribution point "Food bank" distributing "Food" at latitude 50.85 and longitude 4.35
	And "Restos" collected the offer "Pasta 5 kg"
	When "Restos" distributes the offer "Pasta 5 kg" at the distribution point "Food bank"
	Then the request is rejected as forbidden

Scenario: A donation cannot be distributed through a closed point
	Given "Restos" declared the distribution point "Soup kitchen" distributing "Food" at latitude 50.85 and longitude 4.35
	And "Restos" closes the distribution point "Soup kitchen"
	And "Restos" collected the offer "Pasta 5 kg"
	When "Restos" distributes the offer "Pasta 5 kg" at the distribution point "Soup kitchen"
	Then the request is rejected by a business rule

Scenario: A donation cannot be distributed through a point of another category
	Given "Restos" declared the distribution point "Wardrobe" distributing "Clothing" at latitude 50.85 and longitude 4.35
	And "Restos" collected the offer "Pasta 5 kg"
	When "Restos" distributes the offer "Pasta 5 kg" at the distribution point "Wardrobe"
	Then the request is rejected by a business rule

Scenario: The donor knows why a donation could not be distributed
	Given "Restos" collected the offer "Pasta 5 kg"
	When "Restos" declares the offer "Pasta 5 kg" lost because it is "Damaged": "Water damage"
	Then the offer "Pasta 5 kg" is "Lost"
	And "Alice" sees that the offer "Pasta 5 kg" was lost because it is "Damaged": "Water damage"

Scenario: An unusual loss must be explained
	Given "Restos" collected the offer "Pasta 5 kg"
	When "Restos" declares the offer "Pasta 5 kg" lost because it is "Other": ""
	Then the request is rejected by a business rule

Scenario: A donor has nothing to declare lost
	When "Alice" declares the offer "Pasta 5 kg" lost because it is "Expired": ""
	Then the request is rejected by a business rule

# Reservations

Scenario: A reservation not collected in time is released
	Given "Restos" reserves the offer "Pasta 5 kg"
	And 3 days have passed
	When the overdue reservations are released
	Then the offer "Pasta 5 kg" is "Available"

Scenario: A recent reservation is kept
	Given "Restos" reserves the offer "Pasta 5 kg"
	And 2 days have passed
	When the overdue reservations are released
	Then the offer "Pasta 5 kg" is "Reserved"

Scenario: A new intermediary can have 3 donations in its hands
	Given "Restos" collected 2 other donations
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the offer "Pasta 5 kg" is "Reserved"

Scenario Outline: The allowance grows with the donations distributed
	Given "Restos" distributed <distributed> donations
	And "Restos" collected <in hands> other donations
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the request is rejected by a business rule
	And the allowance of "Restos" is <allowance>

	Examples:
		| distributed | in hands | allowance |
		| 0           | 3        | 3         |
		| 4           | 3        | 3         |
		| 5           | 10       | 10        |
		| 20          | 30       | 30        |

Scenario: Publishing a donation again does not free the allowance
	Given "Restos" collected 3 other donations
	And "Restos" published them again
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the request is rejected by a business rule

Scenario: The donations of the intermediary itself do not raise its allowance
	Given "Restos" distributed 5 donations of its own
	Then the allowance of "Restos" is 3

Scenario: An administrator raises the allowance of a known association
	Given "Restos" collected 3 other donations
	And "Admin" sets the allowance of "Restos" to 50
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the offer "Pasta 5 kg" is "Reserved"

Scenario: Only an administrator can change an allowance
	When "Restos" tries to set the allowance of "Restos" to 50
	Then the request is rejected as forbidden

# Suspension

Scenario: A suspended intermediary loses its reservations
	Given "Restos" reserves the offer "Pasta 5 kg"
	When "Admin" suspends "Restos" because "Sells the donations"
	Then the offer "Pasta 5 kg" is "Available"

Scenario: A suspended intermediary cannot reserve any more
	Given "Admin" suspended "Restos" because "Sells the donations"
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the request is rejected as forbidden

Scenario: A suspended intermediary can still tell what became of its stock
	Given "Restos" collected the offer "Pasta 5 kg"
	And "Admin" suspended "Restos" because "Sells the donations"
	When "Restos" declares the offer "Pasta 5 kg" lost because it is "Expired": ""
	Then the offer "Pasta 5 kg" is "Lost"

Scenario: A reinstated intermediary can reserve again
	Given "Admin" suspended "Restos" because "Sells the donations"
	And "Admin" reinstates "Restos"
	When "Restos" reserves the offer "Pasta 5 kg"
	Then the offer "Pasta 5 kg" is "Reserved"

Scenario: Only an administrator can suspend an intermediary
	When "Alice" suspends "Restos" because "I do not like them"
	Then the request is rejected as forbidden

# Abuse reports

Scenario: A donor reports the intermediary who received the donation
	Given "Restos" collected the offer "Pasta 5 kg"
	When "Alice" reports the offer "Pasta 5 kg" for "Resale"
	Then "Admin" sees a pending report about "Restos"

Scenario: A report has no effect until an administrator decides
	Given "Restos" reserves the offer "Pasta 5 kg"
	When "Alice" reports the offer "Pasta 5 kg" for "Resale"
	Then the offer "Pasta 5 kg" is "Reserved"

Scenario: A distribution point can be reported
	Given "Restos" declared the distribution point "Soup kitchen" distributing "Food" at latitude 50.85 and longitude 4.35
	When "Bob" reports the distribution point "Soup kitchen" for "Resale"
	Then "Admin" sees a pending report about "Restos"

Scenario: The same offer is not reported twice by the same person
	Given "Bob" reports the offer "Pasta 5 kg" for "Resale"
	When "Bob" reports the offer "Pasta 5 kg" for "Behaviour"
	Then the request is rejected as a conflict

Scenario: There is nobody to report on an offer I hold alone
	When "Alice" reports the offer "Pasta 5 kg" for "Resale"
	Then the request is rejected by a business rule

Scenario: An offer I cannot see cannot be reported
	Given "Restos" collected the offer "Pasta 5 kg"
	When "Bob" reports the offer "Pasta 5 kg" for "Resale"
	Then the request is rejected as not found

Scenario: An administrator closes a report
	Given "Bob" reports the offer "Pasta 5 kg" for "Resale"
	When "Admin" dismisses the report
	Then there is no pending report

Scenario: Only the administrators read the reports
	When "Restos" reads the abuse reports
	Then the request is rejected as forbidden

# Charter: "Restos" accepted it when applying

Scenario: An intermediary approved before the charter must accept it to reserve
	Given the intermediary "FoodBank" who has not accepted the charter
	When "FoodBank" reserves the offer "Pasta 5 kg"
	Then the request is rejected by a business rule
	And the offer "Pasta 5 kg" is still "Available"

Scenario: Once the charter is accepted, the intermediary can reserve
	Given the intermediary "FoodBank" who has not accepted the charter
	And "FoodBank" accepts the charter
	When "FoodBank" reserves the offer "Pasta 5 kg"
	Then the offer "Pasta 5 kg" is "Reserved"

# Medicines

Scenario: Medicines cannot be donated
	When "Alice" publishes a "Medicine" offer
	Then the request is rejected by a business rule

Scenario: A need of medicine can still be reported
	When "Carol" reports a Soul In Need at latitude 50.851 and longitude 4.352 needing "Medicine"
	Then a Soul In Need is created
